using SQLite;

namespace av_hostel.Models;

[Table("FeeCategories")]
public class FeeCategory
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>e.g. "Tuition Fee", "Hostel Fee", "Exam Fee"</summary>
    [MaxLength(100), NotNull]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    /// <summary>true = charged every month; false = one-time / annual</summary>
    public bool IsMonthly { get; set; } = true;

    public bool IsHostelFee { get; set; }

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
