using Dapper;
using GimDeks.Core.Interfaces;
using GimDeks.Data;
using GimDeks.Data.Repositories;
using Xunit;

namespace GimDeks.Tests.Data;

public sealed class ExtendedDataTests : IDisposable
{
    private readonly string _tempDir;

    public ExtendedDataTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "gimdeks-v20-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void MigrationV4AddsExtendedTablesAndColumns()
    {
        var factory = new SqliteConnectionFactory(Path.Combine(_tempDir, "v4.db"));
        new DatabaseInitializer(factory).EnsureCreated();

        using var connection = factory.CreateConnection();
        var version = connection.ExecuteScalar<long>("PRAGMA user_version;");
        Assert.Equal(12, version);

        var tables = connection.Query<string>(
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('sesi_main','catatan_game','gambar_game','preset_filter','histori_import','snapshot_kapasitas');").ToList();
        Assert.Equal(6, tables.Count);
        var columns = connection.Query<string>("SELECT name FROM pragma_table_info('storage');").ToList();
        Assert.Contains("grup", columns);
        var indexes = connection.Query<string>("SELECT name FROM sqlite_master WHERE type = 'index' AND name IN ('ix_riwayat_dari','ix_riwayat_ke');").ToList();
        Assert.Equal(2, indexes.Count);
        var newTables = connection.Query<string>(
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('aktivitas','profil_luncur','field_kustom','nilai_field');").ToList();
        Assert.Equal(4, newTables.Count);
        var v8Tables = connection.Query<string>(
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('aturan_otomatis','save_game','mod_game');").ToList();
        Assert.Equal(3, v8Tables.Count);
        var v9Tables = connection.Query<string>(
            "SELECT name FROM sqlite_master WHERE type = 'table' AND name IN ('health_ignore','duplicate_exception','backup_meta');").ToList();
        Assert.Equal(3, v9Tables.Count);
        var storageCols = connection.Query<string>("SELECT name FROM pragma_table_info('storage');").ToList();
        Assert.Contains("folder_path", storageCols);
        var tagCols = connection.Query<string>("SELECT name FROM pragma_table_info('tag');").ToList();
        Assert.Contains("color", tagCols);
        var gameCols = connection.Query<string>("SELECT name FROM pragma_table_info('game');").ToList();
        Assert.Contains("target_minutes", gameCols);
        var activityCols = connection.Query<string>("SELECT name FROM pragma_table_info('aktivitas');").ToList();
        Assert.Contains("before_json", activityCols);
        Assert.Contains("after_json", activityCols);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    [Fact]
    public async Task AutomationSaveAndModRoundtrip()
    {
        var factory = new SqliteConnectionFactory(Path.Combine(_tempDir, "extras.db"));
        new DatabaseInitializer(factory).EnsureCreated();
        var games = new GameRepository(factory);
        var rules = new AutomationRuleRepository(factory);
        var saves = new SaveGameRepository(factory);
        var mods = new ModRepository(factory);

        var gameId = await games.AddAsync(new Core.Models.Game
        {
            Nama = "Extra Game",
            Status = Core.Models.GameStatus.SudahAda,
        });

        var ruleId = await rules.AddAsync(new AutomationRule(0, "Big games", "ukuran_gb", "greater", "50", "set_priority", "3", true, 0));
        var rule = Assert.Single(await rules.GetAllAsync());
        Assert.Equal(ruleId, rule.Id);
        Assert.True(rule.Aktif);
        await rules.SetActiveAsync(ruleId, false);
        Assert.False((await rules.GetAllAsync())[0].Aktif);
        await rules.DeleteAsync(ruleId);
        Assert.Empty(await rules.GetAllAsync());

        var saveId = await saves.AddAsync(gameId, @"D:\Saves\Extra");
        Assert.Single(await saves.GetByGameAsync(gameId));
        await saves.DeleteAsync(saveId);
        Assert.Empty(await saves.GetByGameAsync(gameId));

        var modId = await mods.AddAsync(gameId, "Better UI", @"D:\Mods\ui");
        await mods.SetActiveAsync(modId, true);
        var mod = Assert.Single(await mods.GetByGameAsync(gameId));
        Assert.True(mod.Aktif);
        await mods.DeleteAsync(modId);
        Assert.Empty(await mods.GetByGameAsync(gameId));
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    [Fact]
    public async Task CustomFieldDistinctValuesAndTagColorRoundtrip()
    {
        var factory = new SqliteConnectionFactory(Path.Combine(_tempDir, "fields.db"));
        new DatabaseInitializer(factory).EnsureCreated();
        var fields = new CustomFieldRepository(factory);
        var tags = new TagRepository(factory);
        var games = new GameRepository(factory);

        var fieldId = await fields.AddAsync("Platform", "choice");
        var firstId = await games.AddAsync(new Core.Models.Game { Nama = "First", Status = Core.Models.GameStatus.SudahAda });
        var secondId = await games.AddAsync(new Core.Models.Game { Nama = "Second", Status = Core.Models.GameStatus.SudahAda });
        await fields.SetValuesAsync(firstId, new Dictionary<long, string?> { [fieldId] = "PC" });
        await fields.SetValuesAsync(secondId, new Dictionary<long, string?> { [fieldId] = "PS5" });

        var distinct = await fields.GetDistinctValuesAsync(fieldId);
        Assert.Equal(2, distinct.Count);
        Assert.Contains("PC", distinct);
        Assert.Contains("PS5", distinct);

        var tagId = await tags.EnsureAsync("Fav");
        await tags.SetColorAsync(tagId, "#FFB020");
        var tag = Assert.Single(await tags.GetAllAsync());
        Assert.Equal("#FFB020", tag.Color);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    [Fact]
    public async Task FavoriteRatingAndSessionRoundtrip()
    {
        var factory = new SqliteConnectionFactory(Path.Combine(_tempDir, "round.db"));
        new DatabaseInitializer(factory).EnsureCreated();
        var games = new GameRepository(factory);
        var sessions = new PlaySessionRepository(factory);
        var notes = new GameNoteRepository(factory);

        var id = await games.AddAsync(new Core.Models.Game
        {
            Nama = "Extended Game",
            Status = Core.Models.GameStatus.SudahAda,
            Favorit = true,
            Rating = 4,
            Prioritas = 3,
            FolderPath = @"D:\Games\Extended",
            TotalDetik = 120,
            TargetMinutes = 90,
        });

        var game = await games.GetByIdAsync(id);
        Assert.NotNull(game);
        Assert.True(game!.Favorit);
        Assert.Equal(4, game.Rating);
        Assert.Equal(3, game.Prioritas);
        Assert.Equal(@"D:\Games\Extended", game.FolderPath);
        Assert.Equal(120, game.TotalDetik);
        Assert.Equal(90, game.TargetMinutes);

        var sessionId = await sessions.StartAsync(id, "test");
        await sessions.EndAsync(sessionId, 90);
        var all = await sessions.GetByGameAsync(id);
        Assert.Single(all);
        Assert.Equal(90, all[0].DurasiDetik);
        var totals = await sessions.GetTotalsAsync();
        Assert.Equal(90, totals[id]);

        await notes.AddAsync(id, "A note");
        Assert.Single(await notes.GetByGameAsync(id));
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_tempDir, recursive: true);
    }
}
