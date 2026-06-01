using SQLite;

namespace av_hostel.Models;

[Table("Students")]
public class Student
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(50), Unique, NotNull]
    public string AdmissionNumber { get; set; } = string.Empty;

    [MaxLength(100), NotNull]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100), NotNull]
    public string LastName { get; set; } = string.Empty;

    public DateTime DateOfBirth { get; set; }

    /// <summary>Male, Female, Other</summary>
    [MaxLength(10)]
    public string? Gender { get; set; }

    [MaxLength(10)]
    public string? BloodGroup { get; set; }

    [MaxLength(50)]
    public string? Religion { get; set; }

    /// <summary>General, OBC, SC, ST</summary>
    [MaxLength(50)]
    public string? Category { get; set; }

    [MaxLength(20)]
    public string? AadharNumber { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? State { get; set; }

    [MaxLength(10)]
    public string? PinCode { get; set; }

    // ── Parent / Guardian ──────────────────────────────

    [MaxLength(200)]
    public string? FatherName { get; set; }

    [MaxLength(20)]
    public string? FatherPhone { get; set; }

    [MaxLength(100)]
    public string? FatherOccupation { get; set; }

    [MaxLength(200)]
    public string? MotherName { get; set; }

    [MaxLength(20)]
    public string? MotherPhone { get; set; }

    [MaxLength(20)]
    public string? EmergencyContact { get; set; }

    // ── Academic ──────────────────────────────────────

    [Indexed]
    public int AcademicYearId { get; set; }

    [Indexed]
    public int ClassGradeId { get; set; }

    [Indexed]
    public int? SectionId { get; set; }

    [MaxLength(20)]
    public string? RollNumber { get; set; }

    public DateTime AdmissionDate { get; set; } = DateTime.Now;

    // ── Status ────────────────────────────────────────

    public bool IsActive { get; set; } = true;

    public bool IsHostelResident { get; set; }

    /// <summary>Monthly tuition fee for this student (may differ from the standard fee structure).</summary>
    public decimal MonthlyTuitionFee { get; set; }

    /// <summary>Monthly hostel fee for this student. Only relevant when IsHostelResident = true.</summary>
    public decimal MonthlyHostelFee { get; set; }

    [MaxLength(500)]
    public string? PhotoPath { get; set; }

    [MaxLength(200)]
    public string? PreviousSchool { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
