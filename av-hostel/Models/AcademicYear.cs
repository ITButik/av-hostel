using SQLite;

namespace av_hostel.Models;

[Table("AcademicYears")]
public class AcademicYear
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>e.g. "2025-26"</summary>
    [MaxLength(20), NotNull]
    public string Name { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public bool IsCurrent { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
