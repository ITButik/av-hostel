using SQLite;

namespace av_hostel.Models;

[Table("FeeStructures")]
public class FeeStructure
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int FeeCategoryId { get; set; }

    /// <summary>null means this rate applies to all classes</summary>
    [Indexed]
    public int? ClassGradeId { get; set; }

    [Indexed]
    public int AcademicYearId { get; set; }

    public decimal Amount { get; set; }

    /// <summary>Day of month when fee is due (e.g. 10 = due by 10th)</summary>
    public int DueDayOfMonth { get; set; } = 10;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
