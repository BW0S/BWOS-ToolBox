using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using BWOSToolbox.Models;
using BWOSToolbox.Services;
using BWOSToolbox.ViewModels;

namespace BWOSToolbox;

public partial class MainWindow : Window
{
    private MainViewModel? _viewModel;
    private bool _disposed;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        _viewModel.ThemeChanged += OnThemeChanged;
        DataContext = _viewModel;
        ThemeService.Apply(Resources, _viewModel.CurrentThemeMode, _viewModel.Log);
        RestoreWindowPlacement();
        Loaded += MainWindow_Loaded;
        SizeChanged += MainWindow_SizeChanged;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        SaveWindowPlacement();
        DisposeDataContext();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        DisposeDataContext();
        base.OnClosed(e);
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleWindowState();
            return;
        }

        try
        {
            DragMove();
        }
        catch
        {
            // DragMove can throw if the mouse button state changes mid-drag.
        }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void MaximizeButton_Click(object sender, RoutedEventArgs e)
    {
        ToggleWindowState();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.SetQuickToolsAutoCompact(ActualWidth < 1360);
            await viewModel.InitializeAfterLoadedAsync();
        }
    }

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        _viewModel?.SetQuickToolsAutoCompact(e.NewSize.Width < 1360);
    }

    private void OnThemeChanged(AppThemeMode mode)
    {
        ThemeService.Apply(Resources, mode, _viewModel?.Log);
    }

    private void ToggleWindowState()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void DisposeDataContext()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_viewModel is not null)
        {
            _viewModel.ThemeChanged -= OnThemeChanged;
        }

        if (DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }

        _viewModel = null;
    }

    private void RestoreWindowPlacement()
    {
        if (_viewModel is null)
        {
            return;
        }

        var settings = _viewModel.CurrentSettings;
        var maxWidth = Math.Max(MinWidth, SystemParameters.VirtualScreenWidth);
        var maxHeight = Math.Max(MinHeight, SystemParameters.VirtualScreenHeight);
        Width = Math.Clamp(settings.WindowWidth, MinWidth, maxWidth);
        Height = Math.Clamp(settings.WindowHeight, MinHeight, maxHeight);
        var placementIsValid = false;

        if (settings.WindowLeft.HasValue && settings.WindowTop.HasValue)
        {
            var savedBounds = new Rect(settings.WindowLeft.Value, settings.WindowTop.Value, Width, Height);
            var virtualScreen = new Rect(
                SystemParameters.VirtualScreenLeft,
                SystemParameters.VirtualScreenTop,
                SystemParameters.VirtualScreenWidth,
                SystemParameters.VirtualScreenHeight);
            var visibleBounds = Rect.Intersect(savedBounds, virtualScreen);

            if (visibleBounds.Width >= 120 && visibleBounds.Height >= 120)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = settings.WindowLeft.Value;
                Top = settings.WindowTop.Value;
                placementIsValid = true;
            }
        }

        if (!placementIsValid && (settings.WindowLeft.HasValue || settings.WindowTop.HasValue))
        {
            Width = Math.Clamp(1280, MinWidth, maxWidth);
            Height = Math.Clamp(820, MinHeight, maxHeight);
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        if (settings.WindowMaximized)
        {
            WindowState = WindowState.Maximized;
        }
    }

    private void SaveWindowPlacement()
    {
        if (_viewModel is null)
        {
            return;
        }

        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, ActualWidth, ActualHeight)
            : RestoreBounds;
        _viewModel.SaveWindowPlacement(
            bounds.Width,
            bounds.Height,
            bounds.Left,
            bounds.Top,
            WindowState == WindowState.Maximized);
    }
}
