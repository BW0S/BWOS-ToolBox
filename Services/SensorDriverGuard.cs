using System.IO;

namespace BWOSToolbox.Services;

public sealed class SensorDriverGuard
{
    private readonly AppPaths _paths;
    private readonly LogService _log;
    private readonly Func<bool> _isDebugEnabled;
    private readonly string _debugLogPath;

    public SensorDriverGuard(AppPaths paths, LogService log, Func<bool>? isDebugEnabled = null)
    {
        _paths = paths;
        _log = log;
        _isDebugEnabled = isDebugEnabled ?? (() => false);
        _debugLogPath = Path.Combine(_paths.LogDirectory, "SensorDebug.log");
    }

    public string DebugLogPath => _debugLogPath;

    public bool DetectAndTryCleanupDriverFiles()
    {
        var driverFiles = EnumerateDriverFiles().ToList();
        if (driverFiles.Count == 0)
        {
            return false;
        }

        foreach (var file in driverFiles)
        {
            TryDelete(file);
        }

        return true;
    }

    public bool ResetSensorRuntime()
    {
        var success = true;

        if (Directory.Exists(_paths.SensorRuntimeDirectory))
        {
            IEnumerable<string> runtimeFiles;
            try
            {
                runtimeFiles = Directory
                    .EnumerateFiles(_paths.SensorRuntimeDirectory, "*", SearchOption.AllDirectories)
                    .OrderByDescending(path => path.Length)
                    .ToList();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                WriteDebug($"SensorRuntime listelenemedi: {exception.Message}", force: true);
                return false;
            }

            foreach (var file in runtimeFiles)
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    success = false;
                    WriteDebug($"{Path.GetFileName(file)} temizlenemedi: {exception.Message}", force: true);
                }
            }
        }

        try
        {
            if (Directory.Exists(_paths.SensorRuntimeDirectory))
            {
                Directory.Delete(_paths.SensorRuntimeDirectory, recursive: true);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            success = false;
            WriteDebug($"SensorRuntime klasörü temizlenemedi: {exception.Message}", force: true);
        }

        return success;
    }

    public void EnsureDebugLog()
    {
        try
        {
            Directory.CreateDirectory(_paths.LogDirectory);
            if (!File.Exists(_debugLogPath))
            {
                File.WriteAllText(_debugLogPath, "BWOS Toolbox Sensor Debug Log" + Environment.NewLine);
            }
        }
        catch (Exception exception)
        {
            _log.Error("SensorDebug.log oluşturulamadı.", exception);
        }
    }

    public void WriteDebug(string message, bool force = false)
    {
        if (!force && !_isDebugEnabled())
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(_paths.LogDirectory);
            File.AppendAllText(_debugLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch (Exception exception)
        {
            _log.Technical("Sensor debug logu yazılamadı.", exception);
        }
    }

    private IEnumerable<string> EnumerateDriverFiles()
    {
        foreach (var directory in new[] { _paths.BaseDirectory, _paths.SensorRuntimeDirectory })
        {
            if (!Directory.Exists(directory))
            {
                continue;
            }

            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(directory, "*.sys", SearchOption.TopDirectoryOnly).ToList();
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                WriteDebug($"{directory} sürücü taraması başarısız: {exception.Message}");
                continue;
            }

            foreach (var file in files)
            {
                yield return file;
            }
        }
    }

    private bool TryDelete(string file)
    {
        var fileName = Path.GetFileName(file);
        WriteDebug($"Beklenmeyen sensör sürücüsü algılandı: {fileName}", force: true);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                File.Delete(file);
                WriteDebug($"Sensör sürücüsü silindi: {fileName}", force: true);
                return true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (attempt == 5)
                {
                    WriteDebug($"Sensör sürücüsü silinemedi: {fileName}. {exception.Message}", force: true);
                    return false;
                }

                Thread.Sleep(150);
            }
        }

        return false;
    }
}
