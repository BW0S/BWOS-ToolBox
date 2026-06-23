using System.ComponentModel;
using System.Diagnostics;
using BWOSToolbox.Models;

namespace BWOSToolbox.Services;

public sealed class QuickWindowsToolService
{
    private readonly LogService _log;

    public QuickWindowsToolService(LogService log)
    {
        _log = log;
    }

    public IReadOnlyList<QuickToolAction> CreateDefaultActions()
    {
        return new[]
        {
            new QuickToolAction { Key = "taskmgr", Name = "Görev Yöneticisi", Description = "Çalışan uygulamalar ve kaynak kullanımı.", IconGlyph = "\uE9D9" },
            new QuickToolAction { Key = "services", Name = "Hizmetler", Description = "Windows servislerini yönet.", IconGlyph = "\uE713" },
            new QuickToolAction { Key = "devmgmt", Name = "Aygıt Yöneticisi", Description = "Donanım ve sürücü durumları.", IconGlyph = "\uE772" },
            new QuickToolAction { Key = "eventvwr", Name = "Olay Görüntüleyici", Description = "Sistem ve uygulama günlükleri.", IconGlyph = "\uE9D5" },
            new QuickToolAction { Key = "msinfo32", Name = "Sistem Bilgisi", Description = "Donanım ve işletim sistemi özeti.", IconGlyph = "\uE946" },
            new QuickToolAction { Key = "cmd-admin", Name = "CMD", Description = "Komut İstemi.", IconGlyph = "\uE756", RequiresAdmin = true },
            new QuickToolAction { Key = "powershell-admin", Name = "PowerShell", Description = "PowerShell oturumu.", IconGlyph = "\uE756", RequiresAdmin = true }
        };
    }

    public void Run(QuickToolAction action)
    {
        try
        {
            var startInfo = action.Key switch
            {
                "taskmgr" => Shell("taskmgr.exe"),
                "services" => Shell("services.msc"),
                "devmgmt" => Shell("devmgmt.msc"),
                "eventvwr" => Shell("eventvwr.msc"),
                "msinfo32" => Shell("msinfo32.exe"),
                "cmd-admin" => Admin("cmd.exe"),
                "powershell-admin" => Admin("powershell.exe"),
                _ => throw new InvalidOperationException("Bilinmeyen hızlı araç.")
            };

            Process.Start(startInfo);
            _log.Info($"{action.Name} açıldı.");
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
        {
            _log.Warning($"{action.Name} için UAC isteği iptal edildi.");
        }
    }

    private static ProcessStartInfo Shell(string fileName)
    {
        return new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = true
        };
    }

    private static ProcessStartInfo Admin(string fileName)
    {
        return new ProcessStartInfo
        {
            FileName = fileName,
            UseShellExecute = false
        };
    }
}


