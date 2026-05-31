using SQLite;

namespace av_hostel.Models;

[Table("Sections")]
public class Section
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>e.g. "A", "B", "C"</summary>
    [MaxLength(50), NotNull]
    public string Name { get; set; } = string.Empty;

    [Indexed]
    public int ClassGradeId { get; set; }

    [MaxLength(200)]
    public string? ClassTeacher { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
