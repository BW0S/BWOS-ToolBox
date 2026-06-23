using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Windows;
using System.Windows.Data;
using System.Windows.Threading;
using BWOSToolbox.Models;
using BWOSToolbox.Services;

namespace BWOSToolbox.ViewModels;

public sealed class MainViewModel : ObservableObject, IDisposable
{
    private readonly AppPaths _paths;
    private readonly LogService _log;
    private readonly AppSettingsService _appSettingsService;
    private readonly SensorDriverGuard _sensorDriverGuard;
    private readonly ToolService _toolService;
    private readonly ProcessLauncher _processLauncher;
    private readonly QuickWindowsToolService _quickWindowsToolService;
    private readonly SystemMonitorService _systemMonitorService;
    private readonly DispatcherTimer _monitorTimer;
    private readonly CancellationTokenSource _monitorCancellation = new();

    private bool _startupInitializationStarted;
    private bool _isRefreshingMetrics;
    private bool _disposed;
    private string _selectedMenu = "Tüm Araçlar";
    private string _searchText = "";
    private string _statusText = "Sistem bilgileri yükleniyor...";
    private bool _hasVisibleTools;
    private SystemMetrics _metrics = new();

    public MainViewModel()
    {
        _paths = new AppPaths();
        _log = new LogService(_paths);
        _appSettingsService = new AppSettingsService(_paths, _log);
        _sensorDriverGuard = new SensorDriverGuard(_paths, _log);
        _toolService = new ToolService(_paths, _log);
        _processLauncher = new ProcessLauncher(_paths, _log);
        _quickWindowsToolService = new QuickWindowsToolService(_log);
        _systemMonitorService = new SystemMonitorService(_appSettingsService, _sensorDriverGuard, _log);

        SidebarItems = new ObservableCollection<string>
        {
            "Tüm Araçlar",
            "Sistem Bakım",
            "Ağ Testleri",
            "Hızlı Araçlar",
            "Ayarlar"
        };

        CpuTemperatureModes = new ObservableCollection<string>
        {
            "Kapalı",
            "Güvenli",
            "Gelişmiş"
        };

        LogCleanupModes = new ObservableCollection<string>
        {
            "Kapalı",
            "7 gün",
            "30 gün"
        };

        ThemeModes = new ObservableCollection<string>
        {
            "Koyu",
            "Açık",
            "Sistem"
        };

        foreach (var action in _quickWindowsToolService.CreateDefaultActions())
        {
            QuickTools.Add(action);
        }

        ToolsView = CollectionViewSource.GetDefaultView(Tools);
        ToolsView.Filter = FilterTool;

        SelectMenuCommand = new RelayCommand(parameter => SelectMenu(parameter?.ToString() ?? "Tüm Araçlar"));
        RefreshToolsCommand = new RelayCommand(_ => _ = RefreshToolsAsync());
        RunToolCommand = new AsyncRelayCommand(parameter => RunToolAsync(parameter as ToolItemViewModel), parameter => parameter is ToolItemViewModel);
        RunQuickToolCommand = new RelayCommand(parameter => RunQuickTool(parameter as QuickToolAction), parameter => parameter is QuickToolAction);
        OpenBatFolderCommand = new RelayCommand(_ => OpenPath(_paths.BatDirectory));
        OpenLogFolderCommand = new RelayCommand(_ => OpenPath(_paths.LogDirectory));
        OpenToolsJsonCommand = new RelayCommand(_ => OpenPath(_paths.ToolsConfigPath));
        OpenSensorDebugLogCommand = new RelayCommand(_ => OpenSensorDebugLog());
        ResetSensorModeCommand = new RelayCommand(_ => ResetSensorMode());
        CreateDesktopShortcutCommand = new RelayCommand(_ => CreateDesktopShortcut());

        _log.EntryWritten += OnLogEntryWritten;
        _appSettingsService.SettingsChanged += OnSettingsChanged;

        _monitorTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _monitorTimer.Tick += async (_, _) => await RefreshMetricsAsync();
    }

    public ObservableCollection<string> SidebarItems { get; }
    public ObservableCollection<ToolItemViewModel> Tools { get; } = new();
    public ICollectionView ToolsView { get; }
    public ObservableCollection<QuickToolAction> QuickTools { get; } = new();
    public ObservableCollection<string> CpuTemperatureModes { get; }
    public ObservableCollection<string> LogCleanupModes { get; }
    public ObservableCollection<string> ThemeModes { get; }
    public ObservableCollection<LogEntry> ActivityLog { get; } = new();

    public RelayCommand SelectMenuCommand { get; }
    public RelayCommand RefreshToolsCommand { get; }
    public AsyncRelayCommand RunToolCommand { get; }
    public RelayCommand RunQuickToolCommand { get; }
    public RelayCommand OpenBatFolderCommand { get; }
    public RelayCommand OpenLogFolderCommand { get; }
    public RelayCommand OpenToolsJsonCommand { get; }
    public RelayCommand OpenSensorDebugLogCommand { get; }
    public RelayCommand ResetSensorModeCommand { get; }
    public RelayCommand CreateDesktopShortcutCommand { get; }

    public string SelectedMenu
    {
        get => _selectedMenu;
        set
        {
            if (SetProperty(ref _selectedMenu, value))
            {
                OnPropertyChanged(nameof(IsToolsPageVisible));
                OnPropertyChanged(nameof(IsQuickToolsPageVisible));
                OnPropertyChanged(nameof(IsSettingsPageVisible));
                OnPropertyChanged(nameof(PageTitle));
                RefreshFilter();
            }
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                RefreshFilter();
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    public SystemMetrics Metrics
    {
        get => _metrics;
        set => SetProperty(ref _metrics, value);
    }

    public bool HasVisibleTools
    {
        get => _hasVisibleTools;
        set => SetProperty(ref _hasVisibleTools, value);
    }

    public bool IsRunningAsAdmin => IsAdministrator();
    public string AdminStatusText => IsRunningAsAdmin ? "Admin: Aktif" : "Admin: Pasif";
    public string PageTitle => SelectedMenu is "Ayarlar" or "Hızlı Araçlar" ? SelectedMenu : "Dashboard";
    public string BatDirectory => _paths.BatDirectory;
    public string LogDirectory => _paths.LogDirectory;
    public string ToolsConfigPath => _paths.ToolsConfigPath;
    public bool IsToolsPageVisible => SelectedMenu is not "Ayarlar" and not "Hızlı Araçlar";
    public bool IsQuickToolsPageVisible => SelectedMenu == "Hızlı Araçlar";
    public bool IsSettingsPageVisible => SelectedMenu == "Ayarlar";
    public string AdvancedCpuSensorDescription => "CPU sıcaklığı bazı sistemlerde güvenli kaynaklardan okunamayabilir. Sorun yaşanırsa Kapalı moda alın.";
    public LogService Log => _log;

    public string SelectedCpuTemperatureMode
    {
        get => ModeToText(_appSettingsService.Current.CpuTemperatureMode);
        set => SetCpuTemperatureModeFromText(value);
    }

    public string SelectedLogCleanupMode
    {
        get => LogCleanupModeToText(_appSettingsService.Current.LogCleanupMode);
        set => SetLogCleanupModeFromText(value);
    }

    public string SelectedThemeMode
    {
        get => ThemeModeToText(_appSettingsService.Current.ThemeMode);
        set => SetThemeModeFromText(value);
    }

    public AppThemeMode CurrentThemeMode => _appSettingsService.Current.ThemeMode;
    public event Action<AppThemeMode>? ThemeChanged;

    public async Task InitializeAfterLoadedAsync()
    {
        if (_startupInitializationStarted || _disposed)
        {
            return;
        }

        _startupInitializationStarted = true;
        StatusText = "Sistem bilgileri yükleniyor...";

        try
        {
            await LoadRecentActivityLogAsync();
            _log.Info("BWOS Toolbox açıldı.");

            if (!IsRunningAsAdmin)
            {
                StatusText = "BWOS Toolbox yönetici olarak açılmalıdır.";
                MessageBox.Show(
                    "BWOS Toolbox yönetici olarak açılmalıdır.",
                    "BWOS Toolbox",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            _ = Task.Run(ApplyLogCleanupSetting);
            await RefreshToolsAsync();

            await Task.Delay(500, _monitorCancellation.Token);
            if (_disposed)
            {
                return;
            }

            _monitorTimer.Start();
            await RefreshMetricsAsync();
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
        catch (Exception exception)
        {
            StatusText = "Açılış işlemleri tamamlanamadı";
            _log.Error("Açılış sonrası işlemler tamamlanamadı.", exception);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _monitorCancellation.Cancel();
        _monitorTimer.Stop();
        _log.EntryWritten -= OnLogEntryWritten;
        _appSettingsService.SettingsChanged -= OnSettingsChanged;
        _systemMonitorService.Dispose();
        _monitorCancellation.Dispose();
    }

    private async Task RefreshToolsAsync()
    {
        try
        {
            StatusText = "Araçlar yükleniyor...";
            var definitions = await Task.Run(_toolService.LoadTools, _monitorCancellation.Token);
            if (_disposed)
            {
                return;
            }

            Tools.Clear();
            foreach (var definition in definitions)
            {
                Tools.Add(new ToolItemViewModel(definition, _paths.BatDirectory));
            }

            RefreshFilter();
            StatusText = Tools.Count == 0
                ? "Batlar klasörüne .bat dosyası ekle"
                : $"{Tools.Count} araç yüklendi";
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
        catch (Exception exception)
        {
            StatusText = "Araçlar yenilenemedi";
            _log.Error("Araç listesi yenilenirken hata oluştu.", exception);
        }
    }

    private async Task LoadRecentActivityLogAsync()
    {
        try
        {
            var entries = await Task.Run(() => _log.ReadRecentEntries(20), _monitorCancellation.Token);
            if (_disposed)
            {
                return;
            }

            ActivityLog.Clear();
            foreach (var entry in entries.OrderByDescending(entry => entry.Timestamp))
            {
                ActivityLog.Add(entry);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
        catch (Exception exception)
        {
            _log.Error("Son işlem geçmişi yüklenemedi.", exception);
        }
    }

    private async Task RunToolAsync(ToolItemViewModel? tool)
    {
        if (tool is null)
        {
            return;
        }

        if (!IsRunningAsAdmin)
        {
            StatusText = "BWOS Toolbox yönetici olarak açılmalıdır.";
            MessageBox.Show(
                "BWOS Toolbox yönetici olarak açılmalıdır.",
                "BWOS Toolbox",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        try
        {
            StatusText = $"{tool.Name} başlatılıyor";
            await _processLauncher.RunBatchAsync(tool.Definition);
            StatusText = $"{tool.Name} başlatıldı";
        }
        catch (Exception exception)
        {
            StatusText = $"{tool.Name} çalıştırılamadı";
            _log.Error($"{tool.Name} çalıştırılırken hata oluştu.", exception);
            MessageBox.Show(
                $"{tool.Name} çalıştırılamadı. Ayrıntılar Loglar klasörüne yazıldı.",
                "BWOS Toolbox",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void RunQuickTool(QuickToolAction? action)
    {
        if (action is null)
        {
            return;
        }

        try
        {
            _quickWindowsToolService.Run(action);
            StatusText = $"{action.Name} açıldı";
        }
        catch (Exception exception)
        {
            StatusText = $"{action.Name} açılamadı";
            _log.Error($"{action.Name} açılırken hata oluştu.", exception);
        }
    }

    private async Task RefreshMetricsAsync()
    {
        if (_disposed || _isRefreshingMetrics)
        {
            return;
        }

        try
        {
            _isRefreshingMetrics = true;
            Metrics = await Task.Run(
                () => _systemMonitorService.ReadAsync(_monitorCancellation.Token),
                _monitorCancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown path.
        }
        catch (Exception exception)
        {
            _log.Error("Sistem bilgileri güncellenemedi.", exception);
        }
        finally
        {
            _isRefreshingMetrics = false;
        }
    }

    private void SelectMenu(string menu)
    {
        SelectedMenu = string.IsNullOrWhiteSpace(menu) ? "Tüm Araçlar" : menu;
    }

    private void RefreshFilter()
    {
        ToolsView.Refresh();
        HasVisibleTools = ToolsView.Cast<ToolItemViewModel>().Any();
    }

    private bool FilterTool(object item)
    {
        if (item is not ToolItemViewModel tool)
        {
            return false;
        }

        var categoryMatches = SelectedMenu == "Tüm Araçlar"
            || SelectedMenu == "Ayarlar"
            || SelectedMenu == "Hızlı Araçlar"
            || string.Equals(tool.Category, SelectedMenu, StringComparison.CurrentCultureIgnoreCase);

        if (!categoryMatches)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return true;
        }

        return Contains(tool.Name, SearchText)
            || Contains(tool.Description, SearchText)
            || Contains(tool.Category, SearchText);
    }

    private void OpenPath(string path)
    {
        try
        {
            if (path == _paths.ToolsConfigPath && !File.Exists(path))
            {
                _toolService.SaveTools(_toolService.LoadTools());
            }

            var target = Directory.Exists(path) ? path : Path.GetDirectoryName(path) ?? _paths.BaseDirectory;
            Process.Start(new ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true,
                WorkingDirectory = target
            });
        }
        catch (Exception exception)
        {
            _log.Error($"{path} açılamadı.", exception);
        }
    }

    private void OpenSensorDebugLog()
    {
        _sensorDriverGuard.WriteDriverLog("Sensör debug logu açıldı.");
        OpenPath(_sensorDriverGuard.DriverLogPath);
    }

    private void ResetSensorMode()
    {
        _appSettingsService.SetCpuTemperatureMode(CpuTemperatureMode.Safe);
        _sensorDriverGuard.WriteDriverLog("CPU sıcaklığı modu varsayılan güvenli moda sıfırlandı.");
        OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
    }

    private void CreateDesktopShortcut()
    {
        object? shell = null;
        object? shortcut = null;

        try
        {
            var exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(exePath))
            {
                throw new InvalidOperationException("Uygulama yolu bulunamadı.");
            }

            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var shortcutPath = Path.Combine(desktop, "BWOS Toolbox.lnk");
            var shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("Windows kısayol servisi bulunamadı.");

            shell = Activator.CreateInstance(shellType);
            shortcut = shellType.InvokeMember("CreateShortcut", System.Reflection.BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });

            var shortcutType = shortcut!.GetType();
            shortcutType.InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { exePath });
            shortcutType.InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { _paths.BaseDirectory });
            shortcutType.InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { exePath });
            shortcutType.InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, shortcut, new object[] { "BWOS Toolbox" });
            shortcutType.InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, shortcut, Array.Empty<object>());

            StatusText = "Masaüstü kısayolu oluşturuldu";
            _log.Info("Masaüstü kısayolu oluşturuldu.");
        }
        catch (Exception exception)
        {
            StatusText = "Masaüstü kısayolu oluşturulamadı";
            _log.Error("Masaüstü kısayolu oluşturulamadı.", exception);
            MessageBox.Show(
                "Masaüstü kısayolu oluşturulamadı. Ayrıntılar Loglar klasörüne yazıldı.",
                "BWOS Toolbox",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            ReleaseComObject(shortcut);
            ReleaseComObject(shell);
        }
    }

    private void SetCpuTemperatureModeFromText(string? value)
    {
        var mode = TextToMode(value);

        if (mode == CpuTemperatureMode.Advanced)
        {
            if (_sensorDriverGuard.DetectAndTryCleanupDriverFiles())
            {
                _appSettingsService.DisableCpuTemperatureMode("Gelişmiş mod öncesi runtime driver dosyası algılandı.");
                OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
                return;
            }

            if (!IsRunningAsAdmin)
            {
                MessageBox.Show(
                    "CPU sıcaklığı için yönetici izni gerekebilir.",
                    "BWOS Toolbox",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            var confirm = MessageBox.Show(
                AdvancedCpuSensorDescription,
                "Gelişmiş CPU sensör modu",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes)
            {
                OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
                return;
            }
        }

        _appSettingsService.SetCpuTemperatureMode(mode);
        OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
    }

    private void SetLogCleanupModeFromText(string? value)
    {
        var mode = TextToLogCleanupMode(value);
        _appSettingsService.SetLogCleanupMode(mode);
        ApplyLogCleanupSetting();
        OnPropertyChanged(nameof(SelectedLogCleanupMode));
    }

    private void ApplyLogCleanupSetting()
    {
        var days = _appSettingsService.Current.LogCleanupMode switch
        {
            LogCleanupMode.SevenDays => 7,
            LogCleanupMode.ThirtyDays => 30,
            _ => 0
        };

        if (days > 0)
        {
            _log.CleanOlderThan(days);
        }
    }

    private void OnLogEntryWritten(LogEntry entry)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted)
        {
            return;
        }

        dispatcher.BeginInvoke(() =>
        {
            ActivityLog.Insert(0, entry);
            while (ActivityLog.Count > 120)
            {
                ActivityLog.RemoveAt(ActivityLog.Count - 1);
            }
        });
    }

    private void OnSettingsChanged()
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.HasShutdownStarted)
        {
            return;
        }

        if (dispatcher.CheckAccess())
        {
            OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
            OnPropertyChanged(nameof(SelectedLogCleanupMode));
            OnPropertyChanged(nameof(SelectedThemeMode));
        }
        else
        {
            dispatcher.Invoke(() =>
            {
                OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
                OnPropertyChanged(nameof(SelectedLogCleanupMode));
                OnPropertyChanged(nameof(SelectedThemeMode));
            });
        }
    }

    private static bool Contains(string source, string search)
    {
        return source.Contains(search, StringComparison.CurrentCultureIgnoreCase);
    }

    private static string ModeToText(CpuTemperatureMode mode)
    {
        return mode switch
        {
            CpuTemperatureMode.Off => "Kapalı",
            CpuTemperatureMode.Advanced => "Gelişmiş",
            _ => "Güvenli"
        };
    }

    private static CpuTemperatureMode TextToMode(string? text)
    {
        return text switch
        {
            "Kapalı" => CpuTemperatureMode.Off,
            "Gelişmiş" => CpuTemperatureMode.Advanced,
            _ => CpuTemperatureMode.Safe
        };
    }

    private static string LogCleanupModeToText(LogCleanupMode mode)
    {
        return mode switch
        {
            LogCleanupMode.SevenDays => "7 gün",
            LogCleanupMode.ThirtyDays => "30 gün",
            _ => "Kapalı"
        };
    }

    private static LogCleanupMode TextToLogCleanupMode(string? text)
    {
        return text switch
        {
            "7 gün" => LogCleanupMode.SevenDays,
            "30 gün" => LogCleanupMode.ThirtyDays,
            _ => LogCleanupMode.Off
        };
    }

    private void SetThemeModeFromText(string? value)
    {
        var mode = TextToThemeMode(value);
        _appSettingsService.SetThemeMode(mode);
        ThemeChanged?.Invoke(mode);
        OnPropertyChanged(nameof(SelectedThemeMode));
    }

    private static string ThemeModeToText(AppThemeMode mode)
    {
        return mode switch
        {
            AppThemeMode.Light => "Açık",
            AppThemeMode.System => "Sistem",
            _ => "Koyu"
        };
    }

    private static AppThemeMode TextToThemeMode(string? text)
    {
        return text switch
        {
            "Açık" => AppThemeMode.Light,
            "Sistem" => AppThemeMode.System,
            _ => AppThemeMode.Dark
        };
    }

    private static void ReleaseComObject(object? instance)
    {
        if (instance is not null && Marshal.IsComObject(instance))
        {
            Marshal.FinalReleaseComObject(instance);
        }
    }

    private static bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }
}


