using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimDeks.Core.Interfaces;

namespace GimDeks.App.ViewModels;

public sealed class ActivityRow
{
    public required ActivityEntry Entry { get; init; }
    public string TimeText => Entry.Waktu.Length >= 16 ? Entry.Waktu[..16].Replace('T', ' ') : Entry.Waktu;
    public string ActionText => Services.Loc.Get("Ui_Activity_" + Entry.Aksi.Replace("-", "_"));
}

public partial class ActivityViewModel : ObservableObject, IRefreshable
{
    private readonly IActivityRepository _activity;

    public ActivityViewModel(IActivityRepository activity) => _activity = activity;

    public ObservableCollection<ActivityRow> Rows { get; } = new();

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private string _actionFilter = "";

    public Task RefreshAsync() => LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        Rows.Clear();
        var entries = await Task.Run(() => _activity.GetRecentAsync(200));
        var filter = ActionFilter.Trim();
        foreach (var entry in entries.Where(e => filter.Length == 0
            || e.Aksi.Contains(filter, StringComparison.OrdinalIgnoreCase)
            || e.Detail.Contains(filter, StringComparison.OrdinalIgnoreCase)))
        {
            Rows.Add(new ActivityRow { Entry = entry });
        }
        StatusText = Services.Loc.Format("Ui_Activity_Count", Rows.Count);
    }

    partial void OnActionFilterChanged(string value) => _ = LoadAsync();

    [RelayCommand]
    private void ExportCsv()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            FileName = "gimdeks-activity.csv",
            Title = Services.Loc.Get("Ui_Activity_Export"),
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }
        try
        {
            using var writer = new System.IO.StreamWriter(dialog.FileName, false, new System.Text.UTF8Encoding(true));
            writer.WriteLine("Waktu;Aksi;Game;Detail");
            foreach (var row in Rows)
            {
                writer.WriteLine(string.Join(";",
                    row.Entry.Waktu.Replace(';', ','),
                    row.Entry.Aksi.Replace(';', ','),
                    (row.Entry.GameId?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? ""),
                    row.Entry.Detail.Replace(';', ',')));
            }
            StatusText = Services.Loc.Get("Ui_Activity_Exported");
        }
        catch (Exception exception)
        {
            Services.CrashLog.Write(exception);
        }
    }
}
