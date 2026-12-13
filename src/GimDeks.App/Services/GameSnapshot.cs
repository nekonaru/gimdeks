using System.Text.Json;
using GimDeks.Core.Models;

namespace GimDeks.App.Services;

/// <summary>Serializes the editable fields of a game for activity undo snapshots.</summary>
public static class GameSnapshot
{
    public static string Serialize(Game game, IReadOnlyList<string>? tagNames = null,
        IReadOnlyDictionary<long, string?>? customValues = null) => JsonSerializer.Serialize(new
    {
        game.Nama,
        game.Versi,
        game.UkuranGb,
        Status = game.Status.ToString(),
        game.StorageId,
        game.AsalStorage,
        game.Alasan,
        game.Catatan,
        game.PathExe,
        game.Favorit,
        game.Rating,
        game.Prioritas,
        game.FolderPath,
        game.TargetMinutes,
        game.SelesaiMain,
        Tags = tagNames,
        Custom = customValues?.ToDictionary(pair => pair.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), pair => pair.Value),
    });

    public static void Apply(Game game, string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        if (root.TryGetProperty("Nama", out var nama)) game.Nama = nama.GetString() ?? game.Nama;
        if (root.TryGetProperty("Versi", out var versi)) game.Versi = versi.ValueKind == JsonValueKind.Null ? null : versi.GetString();
        if (root.TryGetProperty("UkuranGb", out var ukuran)) game.UkuranGb = ukuran.GetDouble();
        if (root.TryGetProperty("Status", out var status) && Enum.TryParse<GameStatus>(status.GetString(), ignoreCase: true, out var parsedStatus)) game.Status = parsedStatus;
        if (root.TryGetProperty("StorageId", out var storageId)) game.StorageId = storageId.ValueKind == JsonValueKind.Null ? null : storageId.GetInt64();
        if (root.TryGetProperty("AsalStorage", out var asal)) game.AsalStorage = asal.ValueKind == JsonValueKind.Null ? null : asal.GetString();
        if (root.TryGetProperty("Alasan", out var alasan)) game.Alasan = alasan.ValueKind == JsonValueKind.Null ? null : alasan.GetString();
        if (root.TryGetProperty("Catatan", out var catatan)) game.Catatan = catatan.ValueKind == JsonValueKind.Null ? null : catatan.GetString();
        if (root.TryGetProperty("PathExe", out var path)) game.PathExe = path.ValueKind == JsonValueKind.Null ? null : path.GetString();
        if (root.TryGetProperty("Favorit", out var favorit)) game.Favorit = favorit.GetBoolean();
        if (root.TryGetProperty("Rating", out var rating)) game.Rating = rating.GetInt32();
        if (root.TryGetProperty("Prioritas", out var prioritas)) game.Prioritas = prioritas.GetInt32();
        if (root.TryGetProperty("FolderPath", out var folder)) game.FolderPath = folder.ValueKind == JsonValueKind.Null ? null : folder.GetString();
        if (root.TryGetProperty("TargetMinutes", out var target)) game.TargetMinutes = target.GetInt32();
        if (root.TryGetProperty("SelesaiMain", out var selesai)) game.SelesaiMain = selesai.GetBoolean();
    }
}
