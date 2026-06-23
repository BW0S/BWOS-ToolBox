using System.IO;
using System.Windows;
using System.Windows.Threading;
using BWOSToolbox.Services;

namespace BWOSToolbox;

public partial class App : Application
{
    private static volatile bool _isExiting;

    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        base.OnStartup(e);

        if (SfxBootstrap.TryInstallAndLaunch(e.Args))
        {
            Shutdown();
            return;
        }

        try
        {
            var window = new MainWindow();
            MainWindow = window;
            window.Show();
        }
        catch (Exception exception)
        {
            WriteCrashLog(exception);
            MessageBox.Show(
                "BWOS Toolbox açılamadı. Ayrıntılar Loglar klasörüne yazıldı.",
                "BWOS Toolbox",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _isExiting = true;
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;

        try
        {
            foreach (Window window in Windows)
            {
                if (window.DataContext is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            CpuTemperatureService.ShutdownAll();
        }
        catch (Exception exception) when (IsBenignShutdownException(exception))
        {
            // Native runtime cleanup can throw during shutdown on some systems; do not log noise.
        }
        catch (Exception exception)
        {
            WriteCrashLog(exception);
        }
        finally
        {
            base.OnExit(e);
        }
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (IsBenignShutdownException(e.Exception))
        {
            e.Handled = true;
            return;
        }

        WriteCrashLog(e.Exception);
        MessageBox.Show(
            "Beklenmeyen bir hata oluştu. Ayrıntılar Loglar klasörüne yazıldı.",
            "BWOS Toolbox",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }

    private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            if (IsBenignShutdownException(exception))
            {
                return;
            }

            WriteCrashLog(exception);
        }
    }

    private static void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        if (IsBenignShutdownException(e.Exception))
        {
            e.SetObserved();
            return;
        }

        WriteCrashLog(e.Exception);
        e.SetObserved();
    }

    private static void WriteCrashLog(Exception exception)
    {
        if (IsBenignShutdownException(exception))
        {
            return;
        }

        try
        {
            var logDirectory = Path.Combine(AppPaths.ResolveDataDirectory(), "Loglar");
            Directory.CreateDirectory(logDirectory);
            var logFile = Path.Combine(logDirectory, $"hata-{DateTime.Now:yyyy-MM-dd}.log");
            File.AppendAllText(logFile, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // Crash logging must never cause a second crash.
        }
    }

    private static bool IsBenignShutdownException(Exception exception)
    {
        if (exception is AggregateException aggregate)
        {
            return aggregate.Flatten().InnerExceptions.All(IsBenignShutdownException);
        }

        if (exception is not DllNotFoundException)
        {
            return false;
        }

        var stackTrace = exception.StackTrace ?? "";
        return _isExiting
            || stackTrace.Contains("__std_type_info_destroy_list", StringComparison.Ordinal)
            || stackTrace.Contains("__scrt_uninitialize_type_info", StringComparison.Ordinal)
            || stackTrace.Contains("_app_exit_callback", StringComparison.Ordinal)
            || stackTrace.Contains("ModuleUninitializer.SingletonDomainUnload", StringComparison.Ordinal);
    }
}


