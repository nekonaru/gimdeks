using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GimDeks.App.Services;
using GimDeks.Core.Interfaces;
using GimDeks.Core.Models;
using GimDeks.Core.Rules;

namespace GimDeks.App.ViewModels;

public sealed class DuplicateMember
{
    public required Game Game { get; init; }
    public required string StorageName { get; init; }
    public required bool IsKeeper { get; init; }

    private static CultureInfo IdId => Services.AppCulture.Current;

    public string UkuranText => $"{Game.UkuranGb.ToString("N1", IdId)} GB";
    public string StatusText => Game.Status switch
    {
        GameStatus.BelumDownload => Services.Loc.Get("Ui_Status_BelumDownload"),
        GameStatus.SudahAda => Services.Loc.Get("Ui_Status_SudahAda"),
        _ => Services.Loc.Get("Ui_Status_BelumDownload"),
    };
}

public sealed class DuplicateGroup
{
    public required string Key { get; init; }
    public required List<DuplicateMember> Members { get; init; }
    public string Confidence => Members.Select(m => m.Game.Nama).Distinct(StringComparer.OrdinalIgnoreCase).Count() <= 1
        ? Services.Loc.Get("Ui_Duplicate_Exact")
        : Services.Loc.Get("Ui_Duplicate_Likely");
}

public partial class DuplicatesViewModel : ObservableObject, IRefreshable
{
    private readonly IGameRepository _gameRepository;
    private readonly IStorageRepository _storageRepository;
    private readonly IMaintenanceRepository _maintenance;

    [ObservableProperty]
    private string _summaryText = "";

    [ObservableProperty]
    private string _statusText = "";

    public DuplicatesViewModel(IGameRepository gameRepository, IStorageRepository storageRepository, IMaintenanceRepository maintenance)
    {
        _gameRepository = gameRepository;
        _storageRepository = storageRepository;
        _maintenance = maintenance;
        Groups = new ObservableCollection<DuplicateGroup>();
    }

    public ObservableCollection<DuplicateGroup> Groups { get; }

    public Task RefreshAsync() => ReloadAsync();

    [RelayCommand]
    private async Task ReloadAsync()
    {
        var games = (await _gameRepository.GetAllAsync())
            .Where(g => g.Status is GameStatus.BelumDownload or GameStatus.SudahAda)
            .ToList();
        var storageNames = (await _storageRepository.GetAllAsync()).ToDictionary(s => s.Id, s => s.Nama);
        var exceptions = (await _maintenance.GetDuplicateExceptionsAsync())
            .Select(p => (p.A, p.B)).ToHashSet();

        Groups.Clear();
        var groups = games
            .GroupBy(g => GameNameNormalizer.Normalize(g.Nama))
            .Where(g => g.Count() > 1 && g.Key.Length > 0)
            .OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase);

        foreach (var group in groups)
        {
            var members = group
                .OrderBy(g => g.Urutan)
                .ThenBy(g => g.Id)
                .Select((g, index) => new DuplicateMember
                {
                    Game = g,
                    StorageName = g.StorageId is { } id && storageNames.TryGetValue(id, out var name) ? name : Services.Loc.Get("Ui_NoStorage"),
                    IsKeeper = index == 0,
                })
                .ToList();

            if (members.Count > 1 && members.All(m =>
                members.All(o => m.Game.Id == o.Game.Id
                    || exceptions.Contains((Math.Min(m.Game.Id, o.Game.Id), Math.Max(m.Game.Id, o.Game.Id))))))
            {
                continue;
            }

            Groups.Add(new DuplicateGroup { Key = group.Key, Members = members });
        }

        SummaryText = Groups.Count == 0
            ? Services.Loc.Get("Ui_NoDuplicatesFound")
            : Services.Loc.Format("Ui_DuplicateGroups", Groups.Count, Groups.Sum(g => g.Members.Count));
        StatusText = "";
    }

    [RelayCommand]
    private async Task IgnoreGroupAsync(DuplicateGroup? group)
    {
        if (group is null)
        {
            return;
        }
        var ids = group.Members.Select(m => m.Game.Id).ToList();
        for (var i = 0; i < ids.Count; i++)
        {
            for (var j = i + 1; j < ids.Count; j++)
            {
                await _maintenance.AddDuplicateExceptionAsync(ids[i], ids[j]);
            }
        }
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task DeleteDuplicatesAsync(DuplicateGroup? group)
    {
        if (group is null)
        {
            return;
        }

        var losers = group.Members.Where(m => !m.IsKeeper).ToList();
        if (!DialogService.Confirm(
                Services.Loc.Get("Ui_DeleteDuplicatesTitle"),
                Services.Loc.Format("Ui_DeleteDuplicatesBody", losers.Count, group.Key, group.Members.First(m => m.IsKeeper).Game.Nama)))
        {
            return;
        }

        foreach (var member in losers)
        {
            await _gameRepository.DeleteAsync(member.Game.Id);
        }

        StatusText = Services.Loc.Format("Ui_DeleteDuplicatesDone", losers.Count);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task EliminateDuplicatesAsync(DuplicateGroup? group)
    {
        if (group is null)
        {
            return;
        }

        var losers = group.Members.Where(m => !m.IsKeeper).ToList();
        if (!DialogService.Confirm(
                Services.Loc.Get("Ui_Duplicates_EliminateTitle"),
                Services.Loc.Format("Ui_EliminateDuplicatesBody", losers.Count, group.Key)))
        {
            return;
        }

        foreach (var member in losers)
        {
            var game = member.Game;
            game.Status = GameStatus.Dieliminasi;
            game.StorageId = null;
            game.Alasan = Services.Loc.Format("Ui_DuplicateOf", group.Members.First(m => m.IsKeeper).Game.Nama);
            await _gameRepository.UpdateAsync(game);
        }

        StatusText = Services.Loc.Format("Ui_EliminateDuplicatesDone", losers.Count);
        await ReloadAsync();
    }
}
