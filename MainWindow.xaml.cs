using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using BWOSToolbox.ViewModels;

namespace BWOSToolbox;

public partial class MainWindow : Window
{
    private bool _disposed;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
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
        if (DataContext is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}

