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
        Loaded += MainWindow_Loaded;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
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
            await viewModel.InitializeAfterLoadedAsync();
        }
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
}
