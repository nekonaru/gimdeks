using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimDeks.App.Services;
using GimDeks.Core.Interfaces;
using GimDeks.Core.Rules;

namespace GimDeks.App.ViewModels;

public sealed class TagManagerRow
{
    public required GimDeks.Core.Models.Tag Tag { get; init; }
    public string EditName { get; set; } = "";
    public string Color { get; set; } = "";
}

public partial class SettingsViewModel : ObservableObject, IRefreshable
{
    private readonly AppSettingsService _settings;
    private readonly ThemingService _theming;
    private readonly LocalizationService _localization;
    private readonly ICustomFieldRepository _fields;
    private readonly ITagRepository _tags;

    public SettingsViewModel(AppSettingsService settings, ThemingService theming, LocalizationService localization, ICustomFieldRepository fields, ITagRepository tags)
    {
        _settings = settings;
        _theming = theming;
        _localization = localization;
        _fields = fields;
        _tags = tags;
    }

    [ObservableProperty]
    private string _lowSpaceThreshold = "";

    [ObservableProperty]
    private string _backupRetention = "";

    [ObservableProperty]
    private string _weeklyGoal = "";

    [ObservableProperty]
    private string _sessionReminder = "";

    [ObservableProperty]
    private bool _showJourneyCard = true;

    [ObservableProperty]
    private bool _showChartCard = true;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private string _fontScale = "100";

    [ObservableProperty]
    private bool _highContrast;

    [ObservableProperty]
    private bool _isLightTheme;

    [ObservableProperty]
    private string _statusText = "";

    [ObservableProperty]
    private string _newFieldName = "";

    [ObservableProperty]
    private string _newFieldType = "text";

    public IReadOnlyList<CustomField> Fields { get; private set; } = Array.Empty<CustomField>();
    public IReadOnlyList<string> FieldTypes { get; } = new[] { "text", "number", "date", "choice" };
    public ObservableCollection<TagManagerRow> Tags { get; } = new();

    public string LanguageText => string.Equals(_localization.CurrentLanguage, "en", StringComparison.OrdinalIgnoreCase)
        ? Loc.Get("Ui_English") : Loc.Get("Ui_Indonesian");

    public async Task RefreshAsync()
    {
        var settings = _settings.Load();
        LowSpaceThreshold = settings.LowSpaceThresholdGb?.ToString("0", AppCulture.Current) ?? "";
        BackupRetention = settings.BackupRetention.ToString(AppCulture.Current);
        WeeklyGoal = settings.WeeklyGoalMinutes.ToString(AppCulture.Current);
        FontScale = settings.FontScalePercent.ToString(AppCulture.Current);
        SessionReminder = settings.SessionReminderMinutes.ToString(AppCulture.Current);
        ShowJourneyCard = settings.ShowJourneyCard;
        ShowChartCard = settings.ShowChartCard;
        MinimizeToTray = settings.MinimizeToTray;
        HighContrast = settings.HighContrast;
        IsLightTheme = settings.IsLightTheme;
        Fields = await Task.Run(() => _fields.GetAllAsync());
        Tags.Clear();
        var allTags = await Task.Run(() => _tags.GetAllAsync());
        foreach (var tag in allTags)
        {
            Tags.Add(new TagManagerRow { Tag = tag, EditName = tag.Nama, Color = tag.Color ?? "" });
        }
        OnPropertyChanged(nameof(LanguageText));
    }

    [RelayCommand]
    private void Save()
    {
        var settings = _settings.Load();
        var parsed = NumberParser.ParseGb(LowSpaceThreshold.Trim());
        if (parsed is < 0)
        {
            StatusText = Loc.Get("Ui_Settings_InvalidThreshold");
            return;
        }
        settings.LowSpaceThresholdGb = parsed;
        if (int.TryParse(BackupRetention.Trim(), out var retention) && retention is >= 1 and <= 200)
        {
            settings.BackupRetention = retention;
        }
        else
        {
            StatusText = Loc.Get("Ui_Settings_InvalidRetention");
            return;
        }
        settings.IsLightTheme = IsLightTheme;
        if (int.TryParse(FontScale.Trim(), out var scale) && scale is >= 100 and <= 150)
        {
            settings.FontScalePercent = scale;
        }
        settings.HighContrast = HighContrast;
        settings.ShowJourneyCard = ShowJourneyCard;
        settings.ShowChartCard = ShowChartCard;
        settings.MinimizeToTray = MinimizeToTray;
        if (int.TryParse(SessionReminder.Trim(), out var reminder) && reminder is >= 0 and <= 10000)
        {
            settings.SessionReminderMinutes = reminder;
        }
        if (int.TryParse(WeeklyGoal.Trim(), out var goal) && goal is >= 0 and <= 100000)
        {
            settings.WeeklyGoalMinutes = goal;
        }
        _settings.Save(settings);
        (System.Windows.Application.Current.MainWindow as Views.MainWindow)?.ApplyAccessibility(settings);
        _theming.Apply(IsLightTheme);
        StatusText = Loc.Get("Ui_Settings_Saved");
    }

    [RelayCommand]
    private async Task RenameTagAsync(object? parameter)
    {
        if (parameter is not TagManagerRow row) return;
        if (row is null || string.IsNullOrWhiteSpace(row.EditName))
        {
            return;
        }
        await _tags.RenameAsync(row.Tag.Id, row.EditName);
        await RefreshAsync();
    }

    public IReadOnlyList<string> ColorChoices { get; } = new[] { "", "#2EE6C5", "#FFB020", "#FF6B6B", "#6BB8FF", "#B48CFF", "#7BE495" };

    public async Task SetTagColorAsync(TagManagerRow row)
    {
        row.Tag.Color = string.IsNullOrWhiteSpace(row.Color) ? null : row.Color;
        await _tags.SetColorAsync(row.Tag.Id, row.Tag.Color);
    }

    [RelayCommand]
    private async Task MergeTagAsync(object? parameter)
    {
        if (parameter is not TagManagerRow row) return;
        if (row is null || Tags.Count < 2)
        {
            return;
        }
        var target = Tags.FirstOrDefault(t => t.Tag.Id != row.Tag.Id);
        if (target is null)
        {
            return;
        }
        await _tags.MergeAsync(row.Tag.Id, target.Tag.Id);
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task AddFieldAsync()
    {
        if (string.IsNullOrWhiteSpace(NewFieldName))
        {
            return;
        }
        await _fields.AddAsync(NewFieldName, NewFieldType);
        NewFieldName = "";
        await RefreshAsync();
        StatusText = Loc.Get("Ui_Settings_FieldAdded");
    }

    [RelayCommand]
    private async Task DeleteFieldAsync(object? parameter)
    {
        if (parameter is not CustomField field) return;
        if (field is null)
        {
            return;
        }
        await _fields.DeleteAsync(field.Id);
        await RefreshAsync();
    }

    [RelayCommand]
    private void ToggleLanguage()
    {
        _localization.ToggleLanguageAndReopen();
    }
}
