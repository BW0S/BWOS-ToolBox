using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class ProcessLauncher
{
    private readonly AppPaths _paths;
    private readonly LogService _log;

    public ProcessLauncher(AppPaths paths, LogService log)
    {
        _paths = paths;
        _log = log;
    }

    public async Task RunBatchAsync(ToolDefinition tool, CancellationToken cancellationToken = default)
    {
        var batPath = Path.Combine(_paths.BatDirectory, tool.File);
        if (!File.Exists(batPath))
        {
            throw new FileNotFoundException("BAT dosyası bulunamadı.", batPath);
        }

        if (tool.RunInVisibleConsole)
        {
            StartVisibleBatch(tool, batPath);
            return;
        }

        await RunHiddenBatchAsync(tool, batPath, cancellationToken);
    }

    private void StartVisibleBatch(ToolDefinition tool, string batPath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = batPath,
            WorkingDirectory = Path.GetDirectoryName(batPath) ?? _paths.BatDirectory,
            UseShellExecute = true
        };

        try
        {
            Process.Start(startInfo);
            _log.Info($"{tool.Name} görünür konsolda başlatıldı.");
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
        {
            _log.Warning($"{tool.Name} için UAC isteği iptal edildi.");
        }
    }

    private async Task RunHiddenBatchAsync(ToolDefinition tool, string batPath, CancellationToken cancellationToken)
    {
        _log.Info($"{tool.Name} gizli işlem olarak başlatılıyor.");

        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/d /s /c \"\"{batPath}\" < nul\"",
            WorkingDirectory = Path.GetDirectoryName(batPath) ?? _paths.BatDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = await outputTask;
        var error = await errorTask;

        if (!string.IsNullOrWhiteSpace(output))
        {
            _log.Info($"{tool.Name} çıktı:{Environment.NewLine}{TrimForLog(output)}");
        }

        if (!string.IsNullOrWhiteSpace(error))
        {
            _log.Warning($"{tool.Name} hata çıktısı:{Environment.NewLine}{TrimForLog(error)}");
        }

        var result = process.ExitCode == 0 ? "tamamlandı" : $"çıkış kodu {process.ExitCode} ile bitti";
        _log.Info($"{tool.Name} {result}.");
    }

    private static string TrimForLog(string text)
    {
        const int maxLength = 12_000;
        var normalized = text.Trim();
        return normalized.Length <= maxLength
            ? normalized
            : normalized[..maxLength] + Environment.NewLine + "... çıktı kısaltıldı ...";
    }
}


