using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using GimDeks.App.Services;
using GimDeks.App.ViewModels;
using AppPage = GimDeks.App.ViewModels.Page;
using Microsoft.Extensions.DependencyInjection;

namespace GimDeks.App.Views;

public partial class MainWindow : Window
{
    private readonly AppSettingsService _settings;
    private readonly MainViewModel _viewModel;
    private readonly TrayService _tray;

    public MainWindow()
    {
        InitializeComponent();

        _settings = App.Services.GetRequiredService<AppSettingsService>();
        var loaded = _settings.Load();
        if (loaded.IsMaximized)
        {
            WindowState = WindowState.Maximized;
        }
        else
        {
            Width = loaded.WindowWidth;
            Height = loaded.WindowHeight;
            RestoreWindowPosition(loaded);
        }

        _viewModel = App.Services.GetRequiredService<MainViewModel>();
        _tray = App.Services.GetRequiredService<TrayService>();
        _tray.RestoreRequested += OnTrayRestore;
        _tray.QuickPlayRequested += () => _viewModel.OpenMiniCommand.Execute(null);
        _tray.BackupRequested += OnTrayBackup;
        _tray.ExitRequested += () => System.Windows.Application.Current.Shutdown();
        DataContext = _viewModel;
        ApplyAccessibility(loaded);
        App.Services.GetRequiredService<Services.ThemingService>().Apply(_viewModel.IsLightTheme);
        var target = IsValidPage(loaded.LastPage) ? (AppPage)loaded.LastPage : AppPage.Dashboard;
        _viewModel.NavigateTo(target);
        Loaded += OnFirstLoaded;
        Closing += OnClosing;
        StateChanged += OnWindowStateChanged;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.F1)
        {
            _viewModel.OpenShortcutsCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized && _settings.Load().MinimizeToTray)
        {
            Hide();
        }
    }

    private void OnTrayRestore()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }
        Activate();
        Focus();
    }

    private async void OnTrayBackup()
    {
        try
        {
            var backup = App.Services.GetRequiredService<GimDeks.Data.DatabaseBackupService>();
            await Task.Run(async () => await backup.BackupAsync());
            _viewModel.StatusBarText = Services.Loc.Get("Ui_Tray_BackupDone");
        }
        catch (Exception exception)
        {
            CrashLog.Write(exception);
        }
    }

    private void OnFirstLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        Loaded -= OnFirstLoaded;
        if (_settings.Load().ShowOnboarding)
        {
            new OnboardingWindow().ShowDialog();
            _viewModel.RefreshTexts();
        }
        _ = RunStartupMaintenanceAsync();
    }

    private async Task RunStartupMaintenanceAsync()
    {
        try
        {
            var backup = App.Services.GetRequiredService<GimDeks.Data.DatabaseBackupService>();
            var backups = backup.ListBackups();
            var needsBackup = backups.Count == 0
                || backups.Max(System.IO.File.GetCreationTimeUtc) < DateTime.UtcNow.AddDays(-1);
            if (needsBackup)
            {
                await Task.Run(async () => await backup.BackupAsync());
            }
            await _viewModel.Health.RefreshAsync();
        }
        catch (Exception exception)
        {
            CrashLog.Write(exception);
        }
    }

    internal void ApplyAccessibility(AppSettings settings)
    {
        if (RootLayout is null)
        {
            return;
        }
        var scale = Math.Clamp(settings.FontScalePercent, 100, 150) / 100.0;
        RootLayout.LayoutTransform = new System.Windows.Media.ScaleTransform(scale, scale);
        if (settings.HighContrast)
        {
            Resources["GimDeksMuted"] = System.Windows.Media.Brushes.White;
            Resources["GimDeksBorder"] = System.Windows.Media.Brushes.LightGray;
        }
    }

    private static bool IsValidPage(int value) =>
        Enum.IsDefined(typeof(AppPage), value);

    private void RestoreWindowPosition(AppSettings loaded)
    {
        if (loaded.WindowLeft is not { } left || loaded.WindowTop is not { } top)
        {
            return;
        }

        var workLeft = SystemParameters.VirtualScreenLeft;
        var workTop = SystemParameters.VirtualScreenTop;
        var workRight = workLeft + SystemParameters.VirtualScreenWidth;
        var workBottom = workTop + SystemParameters.VirtualScreenHeight;
        if (left + 120 <= workLeft || top + 80 <= workTop || left >= workRight - 120 || top >= workBottom - 80)
        {
            return; // The saved position is off screen (monitor disconnected); stay centered.
        }

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = Math.Clamp(left, workLeft, workRight - 120);
        Top = Math.Clamp(top, workTop, workBottom - 80);
    }

    private void NavList_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: NavItem item } && _viewModel.CurrentPage != item.Page)
        {
            _viewModel.NavigateTo(item.Page);
        }
    }

    private void Window_OnDragEnter(object sender, DragEventArgs e) => UpdateDropTarget(e);

    private void Overlay_OnDragOver(object sender, DragEventArgs e) => UpdateDropTarget(e);

    private void Window_OnDragLeave(object sender, DragEventArgs e)
    {
        _viewModel.SetDropTargetActive(false);
        e.Handled = true;
    }

    private void UpdateDropTarget(DragEventArgs e)
    {
        var file = GetDroppedExcelFile(e);
        e.Effects = file is null ? DragDropEffects.None : DragDropEffects.Copy;
        _viewModel.SetDropTargetActive(file is not null);
        e.Handled = true;
    }

    private void Overlay_OnDragLeave(object sender, DragEventArgs e)
    {
        _viewModel.SetDropTargetActive(false);
        e.Handled = true;
    }

    private void Window_OnDrop(object sender, DragEventArgs e)
    {
        var file = GetDroppedExcelFile(e);
        _viewModel.SetDropTargetActive(false);
        e.Handled = true;
        if (file is null)
        {
            return;
        }

        _viewModel.ImportExport.BeginImportWithFile(file);
        _viewModel.NavigateTo(AppPage.ImportExport);
    }

    private static string? GetDroppedExcelFile(DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return null;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length != 1)
        {
            return null;
        }

        var file = files[0];
        if (!file.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
        {
            return null;
        }

        return file;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        StateChanged -= OnWindowStateChanged;
        _viewModel.StopWatcher();
        try
        {
            App.Services.GetRequiredService<SessionTrackerService>().CloseOpenSessionsAsync().GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            CrashLog.Write(exception);
        }
        var settings = _settings.Load();
        settings.IsMaximized = WindowState == WindowState.Maximized;
        if (WindowState != WindowState.Maximized)
        {
            settings.WindowWidth = Width;
            settings.WindowHeight = Height;
            settings.WindowLeft = Left;
            settings.WindowTop = Top;
        }
        else
        {
            settings.WindowWidth = RestoreBounds.Width;
            settings.WindowHeight = RestoreBounds.Height;
        }

        settings.LastPage = (int)_viewModel.CurrentPage;
        _settings.Save(settings);
    }
}
