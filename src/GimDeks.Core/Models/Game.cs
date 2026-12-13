namespace GimDeks.Core.Models;

public sealed class Game
{
    public long Id { get; set; }
    public required string Nama { get; set; }
    public string? Versi { get; set; }
    public double UkuranGb { get; set; }
    public GameStatus Status { get; set; }
    public bool SelesaiMain { get; set; }
    public long? StorageId { get; set; }
    public string? AsalStorage { get; set; }
    public string? Alasan { get; set; }
    public string? Catatan { get; set; }
    public int Urutan { get; set; }
    public DateTime DibuatPada { get; set; }
    public string? PathExe { get; set; }
    public DateTime? DimainkanPada { get; set; }
    public int JumlahMain { get; set; }
    public bool Favorit { get; set; }
    public int Rating { get; set; }
    public int Prioritas { get; set; }
    public string? FolderPath { get; set; }
    public int TotalDetik { get; set; }
    public int TargetMinutes { get; set; }
}
