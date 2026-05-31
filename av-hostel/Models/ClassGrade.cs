using SQLite;

namespace av_hostel.Models;

[Table("ClassGrades")]
public class ClassGrade
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>e.g. "Class I", "Class X", "Class XII"</summary>
    [MaxLength(100), NotNull]
    public string Name { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }

    [Indexed]
    public int AcademicYearId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
