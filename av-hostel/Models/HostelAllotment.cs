using SQLite;

namespace av_hostel.Models;

[Table("HostelAllotments")]
public class HostelAllotment
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int StudentId { get; set; }

    [Indexed]
    public int RoomId { get; set; }

    /// <summary>e.g. "Bed 1", "Bed 2"</summary>
    [MaxLength(20)]
    public string? BedNumber { get; set; }

    public DateTime AllotmentDate { get; set; } = DateTime.Now;

    public DateTime? VacatingDate { get; set; }

    public bool IsActive { get; set; } = true;

    [Indexed]
    public int AcademicYearId { get; set; }

    [MaxLength(300)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
