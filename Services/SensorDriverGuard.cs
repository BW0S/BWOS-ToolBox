using System.IO;

namespace BWOSToolbox.Services;

public sealed class SensorDriverGuard
{
    private readonly AppPaths _paths;
    private readonly LogService _log;
    private readonly string _driverLogPath;
    private bool _cleanStateLogged;

    public SensorDriverGuard(AppPaths paths, LogService log)
    {
        _paths = paths;
        _log = log;
        _driverLogPath = Path.Combine(_paths.LogDirectory, "SensorDriver.log");
    }

    public string DriverLogPath => _driverLogPath;

    public bool DetectAndTryCleanupDriverFiles()
    {
        _paths.EnsureDirectories();

        var driverFiles = Directory
            .EnumerateFiles(_paths.BaseDirectory, "*.sys", SearchOption.TopDirectoryOnly)
            .ToList();

        if (driverFiles.Count == 0)
        {
            if (!_cleanStateLogged)
            {
                _cleanStateLogged = true;
                WriteDriverLog("Uygulama klasöründe runtime driver dosyası bulunmadı.");
            }

            return false;
        }

        _cleanStateLogged = false;
        foreach (var file in driverFiles)
        {
            TryDelete(file);
        }

        return true;
    }

    public void WriteDriverLog(string message)
    {
        try
        {
            _paths.EnsureDirectories();
            File.AppendAllText(_driverLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
        }
        catch (Exception exception)
        {
            _log.Error("SensorDriver.log yazılamadı.", exception);
        }
    }

    private void TryDelete(string file)
    {
        var fileName = Path.GetFileName(file);
        WriteDriverLog($"Runtime driver dosyası algılandı: {fileName}");

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                File.Delete(file);
                WriteDriverLog($"Runtime driver dosyası silindi: {fileName}");
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                if (attempt == 5)
                {
                    WriteDriverLog($"Runtime driver dosyası silinemedi: {fileName}. Hata: {exception.Message}");
                    return;
                }

                Thread.Sleep(150);
            }
        }
    }
}


