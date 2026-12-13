using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimDeks.Core.Interfaces;
using GimDeks.Core.Models;

namespace GimDeks.App.ViewModels;

public sealed class NoteView
{
    public required GameNote Note { get; init; }
    public string TimeText => Note.DibuatPada.Length >= 16 ? Note.DibuatPada[..16].Replace('T', ' ') : Note.DibuatPada;
}

public sealed class SessionView
{
    public required PlaySession Session { get; init; }
    public string DurationText
    {
        get
        {
            var seconds = Session.DurasiDetik;
            var hours = seconds / 3600;
            var minutes = (seconds % 3600) / 60;
            return hours > 0 ? $"{hours}h {minutes}m" : $"{minutes}m";
        }
    }
    public string StartText => Session.Mulai.Length >= 16 ? Session.Mulai[..16].Replace('T', ' ') : Session.Mulai;
}

public sealed class SaveRow
{
    public required SaveGameEntry Entry { get; init; }
}

public sealed class CustomValueRow
{
    public required string Nama { get; init; }
    public required string Nilai { get; init; }
}

public sealed class ModRow
{
    public required ModEntry Entry { get; init; }
}

public sealed class LaunchProfileRow
{
    public required LaunchProfile Profile { get; init; }
    public string ArgsText => string.IsNullOrWhiteSpace(Profile.Argumen) ? "-" : Profile.Argumen;
}

public sealed class ImageItem
{
    public required GameImage Image { get; init; }
    public required string Path { get; init; }
}

public partial class GameDetailViewModel : ObservableObject
{
    private readonly IGameRepository _games;
    private readonly IGameNoteRepository _notes;
    private readonly IGameImageRepository _images;
    private readonly IPlaySessionRepository _sessions;
    private readonly Services.SessionTrackerService _tracker;
    private readonly ILaunchProfileRepository _profiles;
    private readonly ISaveGameRepository _saves;
    private readonly IModRepository _mods;
    private readonly ICustomFieldRepository _customFields;

    public GameDetailViewModel(Game game, IGameRepository games, IGameNoteRepository notes,
        IGameImageRepository images, IPlaySessionRepository sessions, Services.SessionTrackerService tracker, ILaunchProfileRepository profiles, ISaveGameRepository saves, IModRepository mods, ICustomFieldRepository customFields)
    {
        Game = game;
        _games = games;
        _notes = notes;
        _images = images;
        _sessions = sessions;
        _tracker = tracker;
        _profiles = profiles;
        _saves = saves;
        _mods = mods;
        _customFields = customFields;
    }

    public Game Game { get; }
    public ObservableCollection<NoteView> Notes { get; } = new();
    public ObservableCollection<SessionView> Sessions { get; } = new();
    public ObservableCollection<ImageItem> Images { get; } = new();
    public ObservableCollection<LaunchProfileRow> Profiles { get; } = new();
    public ObservableCollection<SaveRow> SaveGames { get; } = new();
    public ObservableCollection<ModRow> Mods { get; } = new();
    public ObservableCollection<CustomValueRow> CustomValues { get; } = new();

    [ObservableProperty]
    private string _selectedImagePath = "";

    [ObservableProperty]
    private string _newNote = "";

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _sessionStatsText = "";

    public string HeaderText => Services.Loc.Format("Ui_Detail_Header", Game.Nama);

    public async Task LoadAsync()
    {
        IsBusy = true;
        try
        {
            Notes.Clear();
            foreach (var note in await _notes.GetByGameAsync(Game.Id))
            {
                Notes.Add(new NoteView { Note = note });
            }

            Sessions.Clear();
            foreach (var session in await _sessions.GetByGameAsync(Game.Id))
            {
                Sessions.Add(new SessionView { Session = session });
            }
            SessionStatsText = BuildSessionStats(Sessions.Select(s => s.Session).ToList());

            Images.Clear();
            var gallery = Services.CoverFileService.GalleryDirectory(Game.Id);
            foreach (var image in await _images.GetByGameAsync(Game.Id))
            {
                var path = Path.Combine(gallery, image.NamaFile);
                if (File.Exists(path))
                {
                    Images.Add(new ImageItem { Image = image, Path = path });
                }
            }
            SelectedImagePath = Images.FirstOrDefault()?.Path ?? "";

            Profiles.Clear();
            foreach (var profile in await _profiles.GetByGameAsync(Game.Id))
            {
                Profiles.Add(new LaunchProfileRow { Profile = profile });
            }

            CustomValues.Clear();
            var definedFields = await _customFields.GetAllAsync();
            if (definedFields.Count > 0)
            {
                var fieldValues = await _customFields.GetValuesAsync(Game.Id);
                foreach (var defined in definedFields)
                {
                    if (fieldValues.TryGetValue(defined.Id, out var value) && !string.IsNullOrWhiteSpace(value))
                    {
                        CustomValues.Add(new CustomValueRow { Nama = defined.Nama, Nilai = value });
                    }
                }
            }

            SaveGames.Clear();
            foreach (var save in await _saves.GetByGameAsync(Game.Id))
            {
                SaveGames.Add(new SaveRow { Entry = save });
            }

            Mods.Clear();
            foreach (var mod in await _mods.GetByGameAsync(Game.Id))
            {
                Mods.Add(new ModRow { Entry = mod });
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string FormatMinutes(int seconds)
    {
        var minutes = seconds / 60;
        return minutes >= 60 ? $"{minutes / 60}h {minutes % 60}m" : $"{minutes}m";
    }

    private string BuildSessionStats(IReadOnlyList<PlaySession> sessions)
    {
        if (sessions.Count == 0)
        {
            return Services.Loc.Get("Ui_Detail_NoSessions");
        }
        var average = sessions.Average(s => s.DurasiDetik);
        var longest = sessions.Max(s => s.DurasiDetik);
        var weekAgo = DateTime.UtcNow.AddDays(-7);
        var thisWeek = sessions
            .Where(s => DateTime.TryParse(s.Mulai, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal, out var start) && start.ToUniversalTime() >= weekAgo)
            .Sum(s => s.DurasiDetik);
        var text = Services.Loc.Format("Ui_Detail_SessionStats",
            sessions.Count, FormatMinutes((int)Math.Round(average)), FormatMinutes(longest), FormatMinutes(thisWeek));
        if (Game.TargetMinutes > 0)
        {
            text += " | " + Services.Loc.Format("Ui_Detail_TargetProgress", thisWeek / 60, Game.TargetMinutes);
        }
        return text;
    }

    [RelayCommand]
    private async Task AddNoteAsync()
    {
        var text = NewNote.Trim();
        if (text.Length == 0)
        {
            return;
        }
        await _notes.AddAsync(Game.Id, text);
        NewNote = "";
        StatusText = Services.Loc.Get("Ui_Detail_NoteAdded");
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteNoteAsync(object? parameter)
    {
        if (parameter is not NoteView note) return;
        if (note is null)
        {
            return;
        }
        await _notes.DeleteAsync(note.Note.Id);
        await LoadAsync();
    }

    [ObservableProperty]
    private string _newSavePath = "";

    [ObservableProperty]
    private string _newModName = "";

    [ObservableProperty]
    private string _newModPath = "";

    [RelayCommand]
    private async Task AddSaveAsync()
    {
        if (string.IsNullOrWhiteSpace(NewSavePath))
        {
            return;
        }
        await _saves.AddAsync(Game.Id, NewSavePath.Trim());
        NewSavePath = "";
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteSaveAsync(object? parameter)
    {
        if (parameter is not SaveRow row) return;
        if (row is null) return;
        await _saves.DeleteAsync(row.Entry.Id);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task AddModAsync()
    {
        if (string.IsNullOrWhiteSpace(NewModName) || string.IsNullOrWhiteSpace(NewModPath))
        {
            return;
        }
        await _mods.AddAsync(Game.Id, NewModName.Trim(), NewModPath.Trim());
        NewModName = "";
        NewModPath = "";
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ToggleModAsync(object? parameter)
    {
        if (parameter is not ModRow row) return;
        if (row is null) return;
        await _mods.SetActiveAsync(row.Entry.Id, !row.Entry.Aktif);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteModAsync(object? parameter)
    {
        if (parameter is not ModRow row) return;
        if (row is null) return;
        await _mods.DeleteAsync(row.Entry.Id);
        await LoadAsync();
    }

    [RelayCommand]
    private void DryRun(object? parameter)
    {
        if (parameter is not LaunchProfileRow row) return;
        if (row is null)
        {
            return;
        }
        var exe = row.Profile.PathExe;
        var valid = Services.GameLauncherService.IsValidExecutable(exe);
        var working = System.IO.Path.GetDirectoryName(exe) ?? "";
        StatusText = Services.Loc.Format("Ui_Detail_DryRun", row.Profile.Nama,
            (valid ? "" : Services.Loc.Get("Ui_Detail_DryRunInvalid")) + " " + (row.Profile.Argumen ?? "-") + " | " + working);
    }

    [RelayCommand]
    private async Task AddProfileAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Executable (*.exe)|*.exe",
            Title = Services.Loc.Get("Ui_GameDialog_PathExeTitle"),
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var name = System.IO.Path.GetFileNameWithoutExtension(dialog.FileName);
        await _profiles.AddAsync(Game.Id, name, dialog.FileName, null);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task DeleteProfileAsync(object? parameter)
    {
        if (parameter is not LaunchProfileRow row) return;
        if (row is null)
        {
            return;
        }
        await _profiles.DeleteAsync(row.Profile.Id);
        await LoadAsync();
    }

    [RelayCommand]
    private async Task LaunchProfileAsync(object? parameter)
    {
        if (parameter is not LaunchProfileRow row) return;
        if (row is null)
        {
            return;
        }
        if (!Services.GameLauncherService.IsValidExecutable(row.Profile.PathExe))
        {
            StatusText = Services.Loc.Get("Ui_GameList_NoExe");
            return;
        }

        try
        {
            var start = new System.Diagnostics.ProcessStartInfo
            {
                FileName = row.Profile.PathExe,
                WorkingDirectory = System.IO.Path.GetDirectoryName(row.Profile.PathExe) ?? "",
                UseShellExecute = false,
            };
            if (!string.IsNullOrWhiteSpace(row.Profile.Argumen))
            {
                start.Arguments = row.Profile.Argumen;
            }
            System.Diagnostics.Process.Start(start);
            StatusText = Services.Loc.Format("Ui_GameList_Launched", row.Profile.Nama);
        }
        catch (Exception exception)
        {
            Services.CrashLog.Write(exception);
            StatusText = Services.Loc.Get("Ui_GameList_LaunchFailed");
        }
        await Task.CompletedTask;
    }

    [RelayCommand]
    private async Task AddImageAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Images (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp",
            Title = Services.Loc.Get("Ui_Detail_AddImage"),
        };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var directory = Services.CoverFileService.GalleryDirectory(Game.Id);
            Directory.CreateDirectory(directory);
            var name = Guid.NewGuid().ToString("N") + Path.GetExtension(dialog.FileName).ToLowerInvariant();
            File.Copy(dialog.FileName, Path.Combine(directory, name), overwrite: true);
            await _images.AddAsync(Game.Id, name);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            Services.CrashLog.Write(exception);
            StatusText = Services.Loc.Get("Ui_Detail_ImageFailed");
        }
    }

    [RelayCommand]
    private async Task DeleteImageAsync(object? parameter)
    {
        if (parameter is not ImageItem item) return;
        if (item is null)
        {
            return;
        }
        await _images.DeleteAsync(item.Image.Id);
        try { if (File.Exists(item.Path)) File.Delete(item.Path); } catch { /* best effort */ }
        await LoadAsync();
    }

    [RelayCommand]
    private async Task LaunchAsync()
    {
        if (_tracker.IsRunning(Game.Id))
        {
            StatusText = Services.Loc.Get("Ui_GameList_AlreadyRunning");
            return;
        }
        if (!await _tracker.LaunchAsync(Game))
        {
            StatusText = Services.Loc.Get("Ui_GameList_NoExe");
            return;
        }
        StatusText = Services.Loc.Format("Ui_GameList_Launched", Game.Nama);
        await LoadAsync();
    }

    [RelayCommand]
    private void OpenFolder()
    {
        var path = Game.FolderPath;
        if (string.IsNullOrWhiteSpace(path) || !System.IO.Directory.Exists(path))
        {
            StatusText = Services.Loc.Get("Ui_Detail_NoFolder");
            return;
        }
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = "\"" + path + "\"",
                UseShellExecute = false,
            });
        }
        catch (Exception exception)
        {
            Services.CrashLog.Write(exception);
            StatusText = Services.Loc.Get("Ui_Detail_FolderFailed");
        }
    }
}
