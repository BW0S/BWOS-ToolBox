using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Windows;

namespace BWOSToolbox.Services;

internal static class SfxBootstrap
{
#if BWOS_SFX_PACKAGE
    private const string RuntimeArgument = "--sfx-runtime";
    private const string ResourcePrefix = "BWOSToolbox.SfxDefaults.";

    private static readonly (string ResourceName, string RelativePath)[] DefaultFiles =
    {
        ($"{ResourcePrefix}Batlar.Sistem_Dosya_Duzeltici.bat", Path.Combine("Batlar", "Sistem_Dosya_Duzeltici.bat")),
        ($"{ResourcePrefix}Batlar.Tracert_Test.bat", Path.Combine("Batlar", "Tracert_Test.bat")),
        ($"{ResourcePrefix}Batlar.Windows_Cleaner.bat", Path.Combine("Batlar", "Windows_Cleaner.bat")),
        ($"{ResourcePrefix}Ayarlar.appsettings.json", Path.Combine("Ayarlar", "appsettings.json")),
        ($"{ResourcePrefix}Ayarlar.tools.json", Path.Combine("Ayarlar", "tools.json"))
    };
#endif

    public static bool TryInstallAndLaunch(IReadOnlyList<string> arguments)
    {
#if !BWOS_SFX_PACKAGE
        return false;
#else
        if (arguments.Any(argument => string.Equals(argument, RuntimeArgument, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var dataRoot = Path.Combine(localAppData, "BWOS_Toolbox");
        var runtimeDirectory = Path.Combine(dataRoot, "Runtime");
        var runtimeExecutable = Path.Combine(runtimeDirectory, "BWOSToolbox.exe");
        var currentExecutable = Environment.ProcessPath
            ?? throw new InvalidOperationException("SFX çalıştırılabilir dosya yolu bulunamadı.");

        try
        {
            Directory.CreateDirectory(runtimeDirectory);
            Directory.CreateDirectory(Path.Combine(dataRoot, "Ayarlar"));
            Directory.CreateDirectory(Path.Combine(dataRoot, "Batlar"));
            Directory.CreateDirectory(Path.Combine(dataRoot, "Loglar"));

            if (PathsEqual(currentExecutable, runtimeExecutable))
            {
                Environment.SetEnvironmentVariable(AppPaths.DataRootEnvironmentVariable, dataRoot);
                return false;
            }

            UpdateRuntimeIfNeeded(currentExecutable, runtimeExecutable);
            CopyDefaultsIfMissing(dataRoot);
            WriteReadme(dataRoot);
            StartRuntime(runtimeExecutable, runtimeDirectory, dataRoot);
            return true;
        }
        catch (Exception exception)
        {
            WriteBootstrapLog(dataRoot, exception);
            MessageBox.Show(
                "BWOS Toolbox SFX paketi hazırlanamadı. Ayrıntılar Loglar\\sfx-launcher.log dosyasına yazıldı.",
                "BWOS Toolbox",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return true;
        }
#endif
    }

#if BWOS_SFX_PACKAGE
    private static void UpdateRuntimeIfNeeded(string sourceExecutable, string runtimeExecutable)
    {
        var markerPath = Path.Combine(Path.GetDirectoryName(runtimeExecutable)!, ".payload-sha256");
        var sourceHash = ComputeSha256(sourceExecutable);
        var installedHash = File.Exists(markerPath) ? File.ReadAllText(markerPath).Trim() : "";

        if (File.Exists(runtimeExecutable)
            && string.Equals(sourceHash, installedHash, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var temporaryExecutable = runtimeExecutable + ".new";
        File.Copy(sourceExecutable, temporaryExecutable, true);
        File.Move(temporaryExecutable, runtimeExecutable, true);
        File.WriteAllText(markerPath, sourceHash, new UTF8Encoding(false));
    }

    private static void CopyDefaultsIfMissing(string dataRoot)
    {
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var (resourceName, relativePath) in DefaultFiles)
        {
            var destination = Path.Combine(dataRoot, relativePath);
            if (File.Exists(destination))
            {
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            using var resourceStream = assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"SFX kaynağı bulunamadı: {resourceName}");
            using var destinationStream = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            resourceStream.CopyTo(destinationStream);
        }
    }

    private static void WriteReadme(string dataRoot)
    {
        const string text =
            "BWOS Toolbox SFX v1.6\r\n\r\n" +
            "Runtime: %LOCALAPPDATA%\\BWOS_Toolbox\\Runtime\r\n" +
            "Ayarlar, Loglar ve Batlar aynı BWOS_Toolbox klasöründe kalıcı tutulur.\r\n" +
            "Kaldırmak için %LOCALAPPDATA%\\BWOS_Toolbox klasörünü silebilirsiniz.\r\n";

        File.WriteAllText(Path.Combine(dataRoot, "README-SFX.txt"), text, new UTF8Encoding(false));
    }

    private static void StartRuntime(string runtimeExecutable, string runtimeDirectory, string dataRoot)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = runtimeExecutable,
            WorkingDirectory = runtimeDirectory,
            UseShellExecute = false
        };
        startInfo.ArgumentList.Add(RuntimeArgument);
        startInfo.Environment[AppPaths.DataRootEnvironmentVariable] = dataRoot;

        if (Process.Start(startInfo) is null)
        {
            throw new InvalidOperationException("BWOSToolbox.exe başlatılamadı.");
        }
    }

    private static string ComputeSha256(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    private static bool PathsEqual(string first, string second)
    {
        return string.Equals(
            Path.GetFullPath(first).TrimEnd(Path.DirectorySeparatorChar),
            Path.GetFullPath(second).TrimEnd(Path.DirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase);
    }

    private static void WriteBootstrapLog(string dataRoot, Exception exception)
    {
        try
        {
            var logDirectory = Path.Combine(dataRoot, "Loglar");
            Directory.CreateDirectory(logDirectory);
            File.AppendAllText(
                Path.Combine(logDirectory, "sfx-launcher.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}{Environment.NewLine}{Environment.NewLine}",
                new UTF8Encoding(false));
        }
        catch
        {
            // SFX hata kaydı ikincil bir hataya neden olmamalı.
        }
    }
#endif
}
