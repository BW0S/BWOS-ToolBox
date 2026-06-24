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
    private bool _isQuickToolsPanelExpanded = true;
    private bool _quickToolsUserExpanded = true;
    private bool _quickToolsAutoCompact;
    private string _toastText = "";
    private bool _isToastVisible;
    private readonly DispatcherTimer _toastTimer;

    public MainViewModel()
    {
        _paths = new AppPaths();
        _log = new LogService(_paths);
        _appSettingsService = new AppSettingsService(_paths, _log);
        _sensorDriverGuard = new SensorDriverGuard(
            _paths,
            _log,
            () => _appSettingsService.Current.SensorDebugEnabled);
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
            "Gelişmiş",
            "Otomatik"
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
        RefreshDashboardCommand = new RelayCommand(_ => _ = RefreshDashboardAsync());
        RunToolCommand = new AsyncRelayCommand(parameter => RunToolAsync(parameter as ToolItemViewModel), parameter => parameter is ToolItemViewModel);
        RunQuickToolCommand = new RelayCommand(parameter => RunQuickTool(parameter as QuickToolAction), parameter => parameter is QuickToolAction);
        OpenBatFolderCommand = new RelayCommand(_ => OpenPath(_paths.BatDirectory));
        OpenLogFolderCommand = new RelayCommand(_ => OpenPath(_paths.LogDirectory));
        OpenToolsJsonCommand = new RelayCommand(_ => OpenPath(_paths.ToolsConfigPath));
        OpenSensorDebugLogCommand = new RelayCommand(_ => OpenSensorDebugLog());
        ResetSensorModeCommand = new RelayCommand(_ => ResetSensorMode());
        CreateDesktopShortcutCommand = new RelayCommand(_ => CreateDesktopShortcut());
        ClearSearchCommand = new RelayCommand(_ => SearchText = "");
        ClearActivityLogCommand = new RelayCommand(_ => ActivityLog.Clear());
        ToggleQuickToolsPanelCommand = new RelayCommand(_ => ToggleQuickToolsPanel());

        _log.EntryWritten += OnLogEntryWritten;
        _appSettingsService.SettingsChanged += OnSettingsChanged;

        _monitorTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _monitorTimer.Tick += async (_, _) => await RefreshMetricsAsync();

        _toastTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            IsToastVisible = false;
        };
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
    public RelayCommand RefreshDashboardCommand { get; }
    public AsyncRelayCommand RunToolCommand { get; }
    public RelayCommand RunQuickToolCommand { get; }
    public RelayCommand OpenBatFolderCommand { get; }
    public RelayCommand OpenLogFolderCommand { get; }
    public RelayCommand OpenToolsJsonCommand { get; }
    public RelayCommand OpenSensorDebugLogCommand { get; }
    public RelayCommand ResetSensorModeCommand { get; }
    public RelayCommand CreateDesktopShortcutCommand { get; }
    public RelayCommand ClearSearchCommand { get; }
    public RelayCommand ClearActivityLogCommand { get; }
    public RelayCommand ToggleQuickToolsPanelCommand { get; }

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

    public bool IsQuickToolsPanelExpanded
    {
        get => _isQuickToolsPanelExpanded;
        private set => SetProperty(ref _isQuickToolsPanelExpanded, value);
    }

    public string ToastText
    {
        get => _toastText;
        private set => SetProperty(ref _toastText, value);
    }

    public bool IsToastVisible
    {
        get => _isToastVisible;
        private set => SetProperty(ref _isToastVisible, value);
    }

    public bool IsRunningAsAdmin => IsAdministrator();
    public string AdminStatusText => IsRunningAsAdmin ? "Admin: Aktif" : "Admin: Pasif";
    public string ToolCountText => $"{Tools.Count} araç";
    public string ThemeStatusText => $"Tema: {SelectedThemeMode}";
    public string SensorModeStatusText => $"Sensör: {SelectedCpuTemperatureMode}";
    public string PageTitle => SelectedMenu is "Ayarlar" or "Hızlı Araçlar" ? SelectedMenu : "Dashboard";
    public string BatDirectory => _paths.BatDirectory;
    public string LogDirectory => _paths.LogDirectory;
    public string ToolsConfigPath => _paths.ToolsConfigPath;
    public bool IsToolsPageVisible => SelectedMenu is not "Ayarlar" and not "Hızlı Araçlar";
    public bool IsQuickToolsPageVisible => SelectedMenu == "Hızlı Araçlar";
    public bool IsSettingsPageVisible => SelectedMenu == "Ayarlar";
    public string AdvancedCpuSensorDescription => "Gelişmiş sensör modu bazı sistemlerde düşük seviye sensör erişimi kullanabilir. Sorun yaşarsanız bu modu kapatabilirsiniz.";
    public LogService Log => _log;
    public AppSettings CurrentSettings => _appSettingsService.Current;

    public bool IsSensorDebugEnabled
    {
        get => _appSettingsService.Current.SensorDebugEnabled;
        set
        {
            if (_appSettingsService.Current.SensorDebugEnabled == value)
            {
                return;
            }

            _appSettingsService.SetSensorDebugEnabled(value);
            _log.Info(value ? "Sensör debug logu açıldı." : "Sensör debug logu kapatıldı.");
            OnPropertyChanged();
        }
    }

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

    public void SaveWindowPlacement(
        double width,
        double height,
        double left,
        double top,
        bool maximized)
    {
        try
        {
            _appSettingsService.SaveWindowPlacement(width, height, left, top, maximized);
        }
        catch (Exception exception)
        {
            _log.Technical("Pencere konumu kaydedilemedi.", exception);
        }
    }

    public void SetQuickToolsAutoCompact(bool compact)
    {
        _quickToolsAutoCompact = compact;
        IsQuickToolsPanelExpanded = !compact && _quickToolsUserExpanded;
    }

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
        _toastTimer.Stop();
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
            OnPropertyChanged(nameof(ToolCountText));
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
            _log.Info($"{tool.Name} çalıştırıldı.");
            ShowToast($"{tool.Name} başlatıldı.");
        }
        catch (BatchBlockedException)
        {
            const string shortMessage = "BAT dosyası Windows güvenlik ilkesi nedeniyle engellendi.";
            const string userMessage = "Windows bu BAT dosyasını güvenlik ilkesi nedeniyle engelledi. ZIP dosyasına sağ tık > Özellikler > Engellemeyi kaldır yapıp tekrar çıkarın. Devam ederse SFX sürümünü deneyin.";
            StatusText = shortMessage;
            _log.Warning(shortMessage);
            ShowToast("BAT dosyası Windows tarafından engellendi.");
            MessageBox.Show(
                userMessage,
                "BWOS Toolbox",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch (OperationCanceledException)
        {
            StatusText = $"{tool.Name} başlatılmadı";
            _log.Warning($"{tool.Name} başlatma işlemi iptal edildi.");
        }
        catch (Exception exception)
        {
            StatusText = $"{tool.Name} çalıştırılamadı";
            _log.Error($"{tool.Name} çalıştırılırken hata oluştu.", exception);
            ShowToast($"{tool.Name} çalıştırılamadı.");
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
            ShowToast($"{action.Name} açıldı.");
        }
        catch (Exception exception)
        {
            StatusText = $"{action.Name} açılamadı";
            _log.Error($"{action.Name} açılırken hata oluştu.", exception);
            ShowToast($"{action.Name} açılamadı.");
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
            Metrics = await _systemMonitorService.ReadAsync(_monitorCancellation.Token);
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

    private async Task RefreshDashboardAsync()
    {
        await RefreshToolsAsync();
        await RefreshMetricsAsync();
    }

    private void ToggleQuickToolsPanel()
    {
        if (_quickToolsAutoCompact)
        {
            return;
        }

        _quickToolsUserExpanded = !_quickToolsUserExpanded;
        IsQuickToolsPanelExpanded = _quickToolsUserExpanded;
    }

    private void ShowToast(string message)
    {
        ToastText = message;
        IsToastVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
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
        _sensorDriverGuard.EnsureDebugLog();
        OpenPath(_sensorDriverGuard.DebugLogPath);
    }

    private void ResetSensorMode()
    {
        _appSettingsService.SetCpuTemperatureMode(CpuTemperatureMode.Safe);
        _appSettingsService.SetAdvancedSensorConsent(false);
        var cleaned = _sensorDriverGuard.ResetSensorRuntime();
        _log.Info("Sensör modu Güvenli olarak sıfırlandı.");
        StatusText = cleaned
            ? "Sensör modu sıfırlandı"
            : "Sensör runtime temizliği için Windows yeniden başlatılmalıdır";
        if (!cleaned)
        {
            MessageBox.Show(
                "Sensör runtime dosyaları temizlenemedi. Windows'u yeniden başlatıp tekrar deneyin.",
                "BWOS Toolbox",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
        OnPropertyChanged(nameof(SensorModeStatusText));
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
            if (_sensorDriverGuard.DetectAndTryCleanupDriverFiles()
                && !_sensorDriverGuard.ResetSensorRuntime())
            {
                _appSettingsService.DisableCpuTemperatureMode("Sensör runtime dosyaları temizlenemedi.");
                OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
                return;
            }

            if (!_appSettingsService.Current.AdvancedSensorConsent)
            {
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

                _appSettingsService.SetAdvancedSensorConsent(true);
            }
        }

        _appSettingsService.SetCpuTemperatureMode(mode);
        _log.Info($"Sensör modu {ModeToText(mode)} olarak değiştirildi.");
        StatusText = $"Sensör modu: {ModeToText(mode)}";
        OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
        OnPropertyChanged(nameof(SensorModeStatusText));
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
            OnPropertyChanged(nameof(IsSensorDebugEnabled));
            OnPropertyChanged(nameof(ThemeStatusText));
            OnPropertyChanged(nameof(SensorModeStatusText));
        }
        else
        {
            dispatcher.Invoke(() =>
            {
                OnPropertyChanged(nameof(SelectedCpuTemperatureMode));
                OnPropertyChanged(nameof(SelectedLogCleanupMode));
                OnPropertyChanged(nameof(SelectedThemeMode));
                OnPropertyChanged(nameof(IsSensorDebugEnabled));
                OnPropertyChanged(nameof(ThemeStatusText));
                OnPropertyChanged(nameof(SensorModeStatusText));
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
            CpuTemperatureMode.Automatic => "Otomatik",
            _ => "Güvenli"
        };
    }

    private static CpuTemperatureMode TextToMode(string? text)
    {
        return text switch
        {
            "Kapalı" => CpuTemperatureMode.Off,
            "Gelişmiş" => CpuTemperatureMode.Advanced,
            "Otomatik" => CpuTemperatureMode.Automatic,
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
        OnPropertyChanged(nameof(ThemeStatusText));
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


