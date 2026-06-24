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
            if (Process.Start(startInfo) is null)
            {
                throw new InvalidOperationException("BAT işlemi başlatılamadı.");
            }

            _log.Technical($"{tool.Name} görünür konsolda başlatıldı.");
        }
        catch (Win32Exception exception) when (IsPolicyBlocked(exception))
        {
            throw new BatchBlockedException("BAT dosyası Windows güvenlik ilkesi nedeniyle engellendi.", exception);
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
        {
            throw new OperationCanceledException($"{tool.Name} başlatma isteği iptal edildi.", exception);
        }
    }

    private async Task RunHiddenBatchAsync(ToolDefinition tool, string batPath, CancellationToken cancellationToken)
    {
        _log.Technical($"{tool.Name} gizli işlem olarak başlatılıyor.");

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
        try
        {
            process.Start();
        }
        catch (Win32Exception exception) when (IsPolicyBlocked(exception))
        {
            throw new BatchBlockedException("BAT dosyası Windows güvenlik ilkesi nedeniyle engellendi.", exception);
        }

        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = await outputTask;
        var error = await errorTask;

        if (!string.IsNullOrWhiteSpace(output))
        {
            _log.Technical($"{tool.Name} çıktı:{Environment.NewLine}{TrimForLog(output)}");
        }

        if (!string.IsNullOrWhiteSpace(error))
        {
            _log.Technical($"{tool.Name} hata çıktısı:{Environment.NewLine}{TrimForLog(error)}");
        }

        var result = process.ExitCode == 0 ? "tamamlandı" : $"çıkış kodu {process.ExitCode} ile bitti";
        _log.Technical($"{tool.Name} {result}.");
    }

    private static bool IsPolicyBlocked(Win32Exception exception)
    {
        return exception.NativeErrorCode is 455 or 4558;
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


