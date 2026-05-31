using SQLite;

namespace av_hostel.Models;

[Table("Rooms")]
public class Room
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(20), NotNull]
    public string RoomNumber { get; set; } = string.Empty;

    [Indexed]
    public int BlockId { get; set; }

    /// <summary>Maximum number of beds in this room</summary>
    public int Capacity { get; set; } = 4;

    public int Floor { get; set; }

    /// <summary>Single, Double, Triple, Sharing</summary>
    [MaxLength(20)]
    public string RoomType { get; set; } = RoomTypes.Sharing;

    public bool IsActive { get; set; } = true;

    [MaxLength(300)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public static class RoomTypes
{
    public const string Single = "Single";
    public const string Double = "Double";
    public const string Triple = "Triple";
    public const string Sharing = "Sharing";
}
