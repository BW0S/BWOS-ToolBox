using System.Diagnostics;
using System.Globalization;

namespace BWOSToolbox.Services;

public sealed class NvidiaSmiReader
{
    private readonly LogService _log;
    private bool _missingLogged;

    public NvidiaSmiReader(LogService log)
    {
        _log = log;
    }

    public async Task<NvidiaSmiSnapshot?> TryReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "nvidia-smi",
                Arguments = "--query-gpu=utilization.gpu,temperature.gpu,power.draw --format=csv,noheader,nounits",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using var process = new Process { StartInfo = startInfo };
            process.Start();

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
            var waitTask = process.WaitForExitAsync(cancellationToken);
            var finishedTask = await Task.WhenAny(waitTask, Task.Delay(1500, cancellationToken));

            if (finishedTask != waitTask || !process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                    // Best effort timeout cleanup.
                }

                return null;
            }

            var output = await outputTask;
            _ = await errorTask;

            if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(output))
            {
                return null;
            }

            var firstLine = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (firstLine is null)
            {
                return null;
            }

            var parts = firstLine.Split(',').Select(part => part.Trim()).ToArray();
            if (parts.Length < 3)
            {
                return null;
            }

            return new NvidiaSmiSnapshot(
                ParseNullableDouble(parts[0]),
                ParseNullableDouble(parts[1]),
                ParseNullableDouble(parts[2]));
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            if (!_missingLogged)
            {
                _missingLogged = true;
                _log.Info("nvidia-smi bulunamadı veya çalıştırılamadı; GPU bilgisi okunamadı.");
            }

            return null;
        }
        catch
        {
            return null;
        }
    }

    private static double? ParseNullableDouble(string text)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}

public sealed record NvidiaSmiSnapshot(double? UsagePercent, double? TemperatureC, double? PowerW);


