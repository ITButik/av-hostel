using SQLite;

namespace av_hostel.Models;

[Table("Users")]
public class User
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200), NotNull]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200), Unique, NotNull]
    public string Email { get; set; } = string.Empty;

    /// <summary>BCrypt hash — never store plain text</summary>
    [MaxLength(500), NotNull]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>Admin, Accountant, Warden, Clerk</summary>
    [MaxLength(50)]
    public string Role { get; set; } = UserRole.Clerk;

    [MaxLength(20)]
    public string? Phone { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public static class UserRole
{
    public const string Admin = "Admin";
    public const string Accountant = "Accountant";
    public const string Warden = "Warden";
    public const string Clerk = "Clerk";
}
