using System.Globalization;
using System.IO;
using System.Text;
using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class LogService
{
    private readonly AppPaths _paths;
    private readonly object _lock = new();

    public LogService(AppPaths paths)
    {
        _paths = paths;
        _paths.EnsureDirectories();
    }

    public event Action<LogEntry>? EntryWritten;

    public string CurrentLogFile => Path.Combine(_paths.LogDirectory, $"bwos-toolbox-{DateTime.Now:yyyy-MM-dd}.log");
    public string ErrorLogFile => Path.Combine(_paths.LogDirectory, $"hata-{DateTime.Now:yyyy-MM-dd}.log");
    public string TechnicalLogFile => Path.Combine(_paths.LogDirectory, $"teknik-{DateTime.Now:yyyy-MM-dd}.log");

    public void Info(string message)
    {
        Write("Bilgi", message, message, showInActivity: true);
    }

    public void Warning(string message)
    {
        Write("Uyarı", message, message, showInActivity: true);
    }

    public void Error(string message, Exception? exception = null)
    {
        Write("Hata", message, message, showInActivity: true);
        var errorText = exception is null ? message : $"{message}{Environment.NewLine}{exception}";
        AppendToFile(ErrorLogFile, "Hata", errorText);
    }

    public void Technical(string message, Exception? exception = null)
    {
        var fileText = exception is null ? message : $"{message}{Environment.NewLine}{exception}";
        AppendToFile(TechnicalLogFile, "Teknik", fileText);
    }

    public void WriteRawFile(string fileName, string content)
    {
        try
        {
            var safeName = string.Concat(fileName.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
            var path = Path.Combine(_paths.LogDirectory, safeName);
            File.WriteAllText(path, content);
            Info($"{safeName} oluşturuldu.");
        }
        catch (Exception exception)
        {
            Error("Ayrı log dosyası yazılamadı.", exception);
        }
    }

    public void CleanOlderThan(int days)
    {
        if (days <= 0)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(_paths.LogDirectory);
            var cutoff = DateTime.Now.AddDays(-days);
            foreach (var file in Directory.EnumerateFiles(_paths.LogDirectory, "*.log", SearchOption.TopDirectoryOnly))
            {
                var info = new FileInfo(file);
                if (info.LastWriteTime < cutoff)
                {
                    info.Delete();
                }
            }
        }
        catch (Exception exception)
        {
            Error("Eski loglar temizlenemedi.", exception);
        }
    }

    public IReadOnlyList<LogEntry> ReadRecentEntries(int maxEntries)
    {
        if (maxEntries <= 0 || !File.Exists(CurrentLogFile))
        {
            return Array.Empty<LogEntry>();
        }

        try
        {
            return ReadLastLines(CurrentLogFile, maxEntries)
                .Select(ParseLogEntry)
                .Where(entry => entry is not null)
                .Cast<LogEntry>()
                .ToList();
        }
        catch (Exception exception)
        {
            Error("Son log satırları okunamadı.", exception);
            return Array.Empty<LogEntry>();
        }
    }

    private void Write(string level, string displayMessage, string fileMessage, bool showInActivity)
    {
        var entry = new LogEntry
        {
            Timestamp = DateTime.Now,
            Level = level,
            Message = displayMessage
        };

        try
        {
            AppendToFile(CurrentLogFile, level, fileMessage, entry.Timestamp);
        }
        catch
        {
            // UI logging should continue even if the disk log cannot be written.
        }

        if (showInActivity)
        {
            EntryWritten?.Invoke(entry);
        }
    }

    private void AppendToFile(string path, string level, string message, DateTime? timestamp = null)
    {
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(_paths.LogDirectory);
                File.AppendAllText(
                    path,
                    $"[{timestamp ?? DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging failures must not affect the application.
        }
    }

    private static IReadOnlyList<string> ReadLastLines(string path, int maxLines)
    {
        const int bufferSize = 4096;
        const int maxBytesToRead = 128 * 1024;

        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var position = stream.Length;
        var bytes = new List<byte>();
        var buffer = new byte[bufferSize];
        var lineBreaks = 0;

        while (position > 0 && lineBreaks <= maxLines && bytes.Count < maxBytesToRead)
        {
            var readSize = (int)Math.Min(bufferSize, position);
            position -= readSize;
            stream.Seek(position, SeekOrigin.Begin);
            var read = stream.Read(buffer, 0, readSize);

            for (var index = read - 1; index >= 0; index--)
            {
                if (buffer[index] == (byte)'\n')
                {
                    lineBreaks++;
                }
            }

            bytes.InsertRange(0, buffer.Take(read));
        }

        return Encoding.UTF8
            .GetString(bytes.ToArray())
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .TakeLast(maxLines)
            .ToList();
    }

    private static LogEntry? ParseLogEntry(string line)
    {
        var firstEnd = line.IndexOf("] [", StringComparison.Ordinal);
        if (firstEnd <= 1)
        {
            return null;
        }

        var secondEnd = line.IndexOf("] ", firstEnd + 3, StringComparison.Ordinal);
        if (secondEnd <= firstEnd)
        {
            return null;
        }

        var timestampText = line[1..firstEnd];
        var level = line[(firstEnd + 3)..secondEnd];
        var message = line[(secondEnd + 2)..];

        if (!DateTime.TryParseExact(timestampText, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp))
        {
            timestamp = DateTime.Now;
        }

        return new LogEntry
        {
            Timestamp = timestamp,
            Level = level,
            Message = message
        };
    }
}
