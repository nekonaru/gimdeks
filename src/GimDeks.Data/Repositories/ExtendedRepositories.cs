using Dapper;
using GimDeks.Core.Interfaces;
using Microsoft.Data.Sqlite;

namespace GimDeks.Data.Repositories;

public sealed class PlaySessionRepository(SqliteConnectionFactory factory) : IPlaySessionRepository
{
    private static string Stamp(DateTime value) => value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    public async Task<IReadOnlyList<PlaySession>> GetAllAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM sesi_main ORDER BY mulai DESC;", cancellationToken: ct));
        return rows.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<PlaySession>> GetByGameAsync(long gameId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM sesi_main WHERE game_id = @GameId ORDER BY mulai DESC;", new { GameId = gameId }, cancellationToken: ct));
        return rows.Select(Map).ToList();
    }

    public async Task<long> StartAsync(long gameId, string source, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO sesi_main (game_id, mulai, sumber) VALUES (@GameId, @Mulai, @Sumber); SELECT last_insert_rowid();",
            new { GameId = gameId, Mulai = Stamp(DateTime.UtcNow), Sumber = source }, cancellationToken: ct));
    }

    public async Task EndAsync(long sessionId, int durasiDetik, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE sesi_main SET selesai = @Selesai, durasi_detik = @Durasi WHERE id = @Id;",
            new { Selesai = Stamp(DateTime.UtcNow), Durasi = durasiDetik, Id = sessionId }, cancellationToken: ct));
    }

    public async Task CloseOpenSessionsAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE sesi_main
            SET selesai = datetime('now'),
                durasi_detik = MAX(0, CAST(strftime('%s', datetime('now')) - strftime('%s', mulai) AS INTEGER))
            WHERE selesai IS NULL;
            """, cancellationToken: ct));
    }

    public async Task<Dictionary<long, int>> GetTotalsAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT game_id AS GameId, SUM(durasi_detik) AS Total FROM sesi_main GROUP BY game_id;", cancellationToken: ct));
        return rows.ToDictionary<dynamic, long, int>(
            r => (long)r.GameId,
            r => r.Total is null ? 0 : Convert.ToInt32((object)r.Total, System.Globalization.CultureInfo.InvariantCulture));
    }

    private static PlaySession Map(dynamic row) => new(
        (long)row.id,
        (long)row.game_id,
        (string)row.mulai,
        row.selesai is null ? null : (string)row.selesai,
        row.durasi_detik is null ? 0 : Convert.ToInt32(row.durasi_detik, System.Globalization.CultureInfo.InvariantCulture),
        (string)row.sumber);
}

public sealed class GameNoteRepository(SqliteConnectionFactory factory) : IGameNoteRepository
{
    public async Task<IReadOnlyList<GameNote>> GetByGameAsync(long gameId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM catatan_game WHERE game_id = @GameId ORDER BY id DESC;", new { GameId = gameId }, cancellationToken: ct));
        return rows.Select(r => new GameNote((long)r.id, (long)r.game_id, (string)r.isi, (string)r.dibuat_pada)).ToList();
    }

    public async Task<Dictionary<long, string>> GetAllTextByGameAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT game_id AS GameId, GROUP_CONCAT(isi, char(10)) AS Isi FROM catatan_game GROUP BY game_id;",
            cancellationToken: ct));
        return rows.ToDictionary<dynamic, long, string>(
            r => (long)r.GameId,
            r => (string)r.Isi);
    }

    public async Task<long> AddAsync(long gameId, string isi, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO catatan_game (game_id, isi) VALUES (@GameId, @Isi); SELECT last_insert_rowid();",
            new { GameId = gameId, Isi = isi }, cancellationToken: ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM catatan_game WHERE id = @Id;", new { Id = id }, cancellationToken: ct));
    }
}

public sealed class GameImageRepository(SqliteConnectionFactory factory) : IGameImageRepository
{
    public async Task<IReadOnlyList<GameImage>> GetByGameAsync(long gameId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM gambar_game WHERE game_id = @GameId ORDER BY urutan, id;", new { GameId = gameId }, cancellationToken: ct));
        return rows.Select(r => new GameImage((long)r.id, (long)r.game_id, (string)r.nama_file,
            r.urutan is null ? 0 : Convert.ToInt32(r.urutan, System.Globalization.CultureInfo.InvariantCulture))).ToList();
    }

    public async Task<long> AddAsync(long gameId, string namaFile, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO gambar_game (game_id, nama_file, urutan) VALUES (@GameId, @NamaFile, (SELECT COALESCE(MAX(urutan), -1) + 1 FROM gambar_game WHERE game_id = @GameId)); SELECT last_insert_rowid();",
            new { GameId = gameId, NamaFile = namaFile }, cancellationToken: ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM gambar_game WHERE id = @Id;", new { Id = id }, cancellationToken: ct));
    }
}

public sealed class FilterPresetRepository(SqliteConnectionFactory factory) : IFilterPresetRepository
{
    public async Task<IReadOnlyList<FilterPreset>> GetAllAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM preset_filter ORDER BY nama;", cancellationToken: ct));
        return rows.Select(r => new FilterPreset((long)r.id, (string)r.nama, (string)r.definisi_json)).ToList();
    }

    public async Task<long> SaveAsync(string nama, string definisiJson, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO preset_filter (nama, definisi_json) VALUES (@Nama, @Json) ON CONFLICT(nama) DO UPDATE SET definisi_json = excluded.definisi_json; SELECT id FROM preset_filter WHERE nama = @Nama;",
            new { Nama = nama, Json = definisiJson }, cancellationToken: ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM preset_filter WHERE id = @Id;", new { Id = id }, cancellationToken: ct));
    }
}

public sealed class ImportHistoryRepository(SqliteConnectionFactory factory) : IImportHistoryRepository
{
    public async Task<IReadOnlyList<ImportHistory>> GetAllAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM histori_import ORDER BY waktu DESC;", cancellationToken: ct));
        return rows.Select(r => new ImportHistory((long)r.id, (string)r.path, (string)r.mode, (string)r.hasil_json, (string)r.waktu)).ToList();
    }

    public async Task<long> AddAsync(string path, string mode, string hasilJson, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO histori_import (path, mode, hasil_json) VALUES (@Path, @Mode, @Json); SELECT last_insert_rowid();",
            new { Path = path, Mode = mode, Json = hasilJson }, cancellationToken: ct));
    }
}

public sealed class MaintenanceRepository(SqliteConnectionFactory factory) : IMaintenanceRepository
{
    public async Task<IReadOnlyList<string>> GetIgnoresAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return (await connection.QueryAsync<string>(new CommandDefinition(
            "SELECT item_key FROM health_ignore;", cancellationToken: ct))).ToList();
    }

    public async Task AddIgnoreAsync(string key, string alasan, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT OR REPLACE INTO health_ignore (item_key, alasan) VALUES (@Key, @Alasan);",
            new { Key = key, Alasan = alasan }, cancellationToken: ct));
    }

    public async Task RemoveIgnoreAsync(string key, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM health_ignore WHERE item_key = @Key;", new { Key = key }));
    }

    public async Task<IReadOnlyList<(long A, long B)>> GetDuplicateExceptionsAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition("SELECT game_a, game_b FROM duplicate_exception;", cancellationToken: ct));
        return rows.Select(r => ((long)r.game_a, (long)r.game_b)).ToList();
    }

    public async Task AddDuplicateExceptionAsync(long a, long b, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition(
            "INSERT OR IGNORE INTO duplicate_exception (game_a, game_b) VALUES (@A, @B);",
            new { A = Math.Min(a, b), B = Math.Max(a, b) }, cancellationToken: ct));
    }
}

public sealed class AutomationRuleRepository(SqliteConnectionFactory factory) : IAutomationRuleRepository
{
    public async Task<IReadOnlyList<AutomationRule>> GetAllAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition("SELECT * FROM aturan_otomatis ORDER BY urutan, id;", cancellationToken: ct));
        return rows.Select(r => new AutomationRule((long)r.id, (string)r.nama, (string)r.field, (string)r.@operator,
            (string)r.nilai, (string)r.aksi, r.argumen is null ? null : (string)r.argumen,
            Convert.ToInt64(r.aktif) != 0, r.urutan is null ? 0 : Convert.ToInt32(r.urutan))).ToList();
    }

    public async Task<long> AddAsync(AutomationRule rule, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO aturan_otomatis (nama, field, operator, nilai, aksi, argumen, aktif, urutan) VALUES (@Nama,@Field,@Operator,@Nilai,@Aksi,@Argumen,@Aktif,(SELECT COALESCE(MAX(urutan),-1)+1 FROM aturan_otomatis)); SELECT last_insert_rowid();",
            new { rule.Nama, rule.Field, rule.Operator, rule.Nilai, rule.Aksi, rule.Argumen, Aktif = rule.Aktif ? 1 : 0 }, cancellationToken: ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM aturan_otomatis WHERE id = @Id;", new { Id = id }));
    }

    public async Task SetActiveAsync(long id, bool active, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("UPDATE aturan_otomatis SET aktif = @Aktif WHERE id = @Id;",
            new { Aktif = active ? 1 : 0, Id = id }));
    }
}

public sealed class SaveGameRepository(SqliteConnectionFactory factory) : ISaveGameRepository
{
    public async Task<IReadOnlyList<SaveGameEntry>> GetByGameAsync(long gameId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM save_game WHERE game_id = @GameId ORDER BY id DESC;", new { GameId = gameId }));
        return rows.Select(r => new SaveGameEntry((long)r.id, (long)r.game_id, (string)r.path, (string)r.dibuat_pada)).ToList();
    }

    public async Task<long> AddAsync(long gameId, string path, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO save_game (game_id, path) VALUES (@GameId, @Path); SELECT last_insert_rowid();",
            new { GameId = gameId, Path = path }, cancellationToken: ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM save_game WHERE id = @Id;", new { Id = id }));
    }
}

public sealed class ModRepository(SqliteConnectionFactory factory) : IModRepository
{
    public async Task<IReadOnlyList<ModEntry>> GetByGameAsync(long gameId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM mod_game WHERE game_id = @GameId ORDER BY id;", new { GameId = gameId }));
        return rows.Select(r => new ModEntry((long)r.id, (long)r.game_id, (string)r.nama, (string)r.path,
            Convert.ToInt64(r.aktif) != 0, r.catatan is null ? null : (string)r.catatan)).ToList();
    }

    public async Task<long> AddAsync(long gameId, string nama, string path, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO mod_game (game_id, nama, path) VALUES (@GameId, @Nama, @Path); SELECT last_insert_rowid();",
            new { GameId = gameId, Nama = nama, Path = path }, cancellationToken: ct));
    }

    public async Task SetActiveAsync(long id, bool active, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("UPDATE mod_game SET aktif = @Aktif WHERE id = @Id;",
            new { Aktif = active ? 1 : 0, Id = id }));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM mod_game WHERE id = @Id;", new { Id = id }));
    }
}

public sealed class ActivityRepository(SqliteConnectionFactory factory) : IActivityRepository
{
    public async Task<IReadOnlyList<ActivityEntry>> GetRecentAsync(int count, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM aktivitas ORDER BY waktu DESC, id DESC LIMIT @Count;", new { Count = count }));
        return rows.Select(r => new ActivityEntry((long)r.id, (string)r.waktu, (string)r.aksi,
            r.game_id is null ? null : (long)r.game_id, (string)r.detail,
            r.before_json is null ? null : (string)r.before_json,
            r.after_json is null ? null : (string)r.after_json)).ToList();
    }

    public async Task<long> AddAsync(string aksi, long? gameId, string detail, string? beforeJson = null, string? afterJson = null, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO aktivitas (aksi, game_id, detail, before_json, after_json) VALUES (@Aksi, @GameId, @Detail, @BeforeJson, @AfterJson); SELECT last_insert_rowid();",
            new { Aksi = aksi, GameId = gameId, Detail = detail, BeforeJson = beforeJson, AfterJson = afterJson }, cancellationToken: ct));
    }
}

public sealed class LaunchProfileRepository(SqliteConnectionFactory factory) : ILaunchProfileRepository
{
    public async Task<IReadOnlyList<LaunchProfile>> GetByGameAsync(long gameId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM profil_luncur WHERE game_id = @GameId ORDER BY urutan, id;", new { GameId = gameId }));
        return rows.Select(r => new LaunchProfile((long)r.id, (long)r.game_id, (string)r.nama,
            (string)r.path_exe, r.argumen is null ? null : (string)r.argumen,
            r.urutan is null ? 0 : Convert.ToInt32(r.urutan))).ToList();
    }

    public async Task<long> AddAsync(long gameId, string nama, string pathExe, string? argumen, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO profil_luncur (game_id, nama, path_exe, argumen, urutan) VALUES (@GameId, @Nama, @PathExe, @Argumen, (SELECT COALESCE(MAX(urutan), -1) + 1 FROM profil_luncur WHERE game_id = @GameId)); SELECT last_insert_rowid();",
            new { GameId = gameId, Nama = nama, PathExe = pathExe, Argumen = argumen }, cancellationToken: ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM profil_luncur WHERE id = @Id;", new { Id = id }));
    }
}

public sealed class CustomFieldRepository(SqliteConnectionFactory factory) : ICustomFieldRepository
{
    public async Task<IReadOnlyList<CustomField>> GetAllAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition("SELECT * FROM field_kustom ORDER BY urutan, id;", cancellationToken: ct));
        return rows.Select(r => new CustomField((long)r.id, (string)r.nama, (string)r.tipe,
            r.urutan is null ? 0 : Convert.ToInt32(r.urutan))).ToList();
    }

    public async Task<long> AddAsync(string nama, string tipe, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO field_kustom (nama, tipe, urutan) VALUES (@Nama, @Tipe, (SELECT COALESCE(MAX(urutan), -1) + 1 FROM field_kustom)); SELECT last_insert_rowid();",
            new { Nama = nama.Trim(), Tipe = tipe }, cancellationToken: ct));
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        await connection.ExecuteAsync(new CommandDefinition("DELETE FROM field_kustom WHERE id = @Id;", new { Id = id }));
    }

    public async Task<IReadOnlyDictionary<long, string?>> GetValuesAsync(long gameId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT field_id, nilai FROM nilai_field WHERE game_id = @GameId;", new { GameId = gameId }));
        return rows.ToDictionary<dynamic, long, string?>(r => (long)r.field_id, r => r.nilai is null ? null : (string)r.nilai);
    }

    public async Task<IReadOnlyList<string>> GetDistinctValuesAsync(long fieldId, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync<string>(new CommandDefinition(
            "SELECT DISTINCT nilai FROM nilai_field WHERE field_id = @FieldId AND nilai IS NOT NULL AND nilai <> '' ORDER BY nilai;",
            new { FieldId = fieldId }, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task SetValuesAsync(long gameId, IReadOnlyDictionary<long, string?> values, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var pair in values)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "INSERT INTO nilai_field (game_id, field_id, nilai) VALUES (@GameId, @FieldId, @Nilai) ON CONFLICT(game_id, field_id) DO UPDATE SET nilai = excluded.nilai;",
                new { GameId = gameId, FieldId = pair.Key, Nilai = pair.Value }, transaction, cancellationToken: ct));
        }
        transaction.Commit();
    }
}

public sealed class CapacitySnapshotRepository(SqliteConnectionFactory factory) : ICapacitySnapshotRepository
{
    public async Task<long> AddAsync(long storageId, int jumlahGame, double totalGb, CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO snapshot_kapasitas (storage_id, tanggal, jumlah_game, total_gb) VALUES (@StorageId, datetime('now'), @JumlahGame, @TotalGb); SELECT last_insert_rowid();",
            new { StorageId = storageId, JumlahGame = jumlahGame, TotalGb = totalGb }, cancellationToken: ct));
    }

    public async Task AddBatchAsync(IReadOnlyList<(long StorageId, int JumlahGame, double TotalGb)> items, CancellationToken ct = default)
    {
        if (items.Count == 0)
        {
            return;
        }

        using var connection = factory.CreateConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var item in items)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                "INSERT INTO snapshot_kapasitas (storage_id, tanggal, jumlah_game, total_gb) VALUES (@StorageId, datetime('now'), @JumlahGame, @TotalGb);",
                new { StorageId = item.StorageId, JumlahGame = item.JumlahGame, TotalGb = item.TotalGb },
                transaction, cancellationToken: ct));
        }
        transaction.Commit();
    }

    public async Task<IReadOnlyList<CapacitySnapshot>> GetAllAsync(CancellationToken ct = default)
    {
        using var connection = factory.CreateConnection();
        var rows = await connection.QueryAsync(new CommandDefinition(
            "SELECT * FROM snapshot_kapasitas ORDER BY tanggal DESC;", cancellationToken: ct));
        return rows.Select(r => new CapacitySnapshot((long)r.id, (long)r.storage_id, (string)r.tanggal,
            (int)r.jumlah_game, Convert.ToDouble(r.total_gb, System.Globalization.CultureInfo.InvariantCulture))).ToList();
    }
}



