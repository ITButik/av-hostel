using SQLite;

namespace av_hostel.Models;

[Table("HostelBlocks")]
public class HostelBlock
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>e.g. "Boys Block A", "Girls Block"</summary>
    [MaxLength(100), NotNull]
    public string Name { get; set; } = string.Empty;

    /// <summary>Boys, Girls, Mixed</summary>
    [MaxLength(10)]
    public string Type { get; set; } = HostelType.Boys;

    [MaxLength(300)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public static class HostelType
{
    public const string Boys = "Boys";
    public const string Girls = "Girls";
    public const string Mixed = "Mixed";
}
