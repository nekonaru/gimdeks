using System.Drawing;
using WinForms = System.Windows.Forms;

namespace GimDeks.App.Services;

/// <summary>
/// System tray icon with a small menu. The icon lives for the whole session;
/// language changes rebuild the main window but keep this service alive.
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;
    private readonly WinForms.ToolStripMenuItem _openItem = new();
    private readonly WinForms.ToolStripMenuItem _quickItem = new();
    private readonly WinForms.ToolStripMenuItem _backupItem = new();
    private readonly WinForms.ToolStripMenuItem _exitItem = new();

    public event Action? RestoreRequested;
    public event Action? QuickPlayRequested;
    public event Action? BackupRequested;
    public event Action? ExitRequested;

    public TrayService()
    {
        var menu = new WinForms.ContextMenuStrip();
        _openItem.Click += (_, _) => RestoreRequested?.Invoke();
        _quickItem.Click += (_, _) => QuickPlayRequested?.Invoke();
        _backupItem.Click += (_, _) => BackupRequested?.Invoke();
        _exitItem.Click += (_, _) => ExitRequested?.Invoke();
        menu.Items.AddRange(new WinForms.ToolStripItem[] { _openItem, _quickItem, _backupItem, new WinForms.ToolStripSeparator(), _exitItem });
        menu.Opening += (_, _) => RefreshTexts();

        _icon = new WinForms.NotifyIcon
        {
            Icon = LoadIcon(),
            ContextMenuStrip = menu,
            Text = "GimDeks",
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == WinForms.MouseButtons.Left)
            {
                RestoreRequested?.Invoke();
            }
        };
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        _openItem.Text = Loc.Get("Ui_Tray_Open");
        _quickItem.Text = Loc.Get("Ui_Tray_QuickPlay");
        _backupItem.Text = Loc.Get("Ui_Tray_Backup");
        _exitItem.Text = Loc.Get("Ui_Tray_Exit");
    }

    private static Icon LoadIcon()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "assets", "gimdeks.ico");
            if (File.Exists(path))
            {
                return new Icon(path);
            }
        }
        catch
        {
            // Fall through to the system icon.
        }
        return SystemIcons.Application;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
