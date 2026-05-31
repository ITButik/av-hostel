using SQLite;

namespace av_hostel.Models;

[Table("Schools")]
public class School
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200), NotNull]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(10)]
    public string? PinCode { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? Website { get; set; }

    [MaxLength(200)]
    public string? Principal { get; set; }

    [MaxLength(500)]
    public string? LogoPath { get; set; }

    [MaxLength(100)]
    public string? RegistrationNumber { get; set; }

    /// <summary>e.g. CBSE, ICSE, State Board</summary>
    [MaxLength(100)]
    public string? BoardAffiliation { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
