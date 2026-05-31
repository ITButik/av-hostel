using SQLite;

namespace av_hostel.Models;

[Table("FeeTransactions")]
public class FeeTransaction
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int StudentId { get; set; }

    [Indexed]
    public int FeeCategoryId { get; set; }

    [Indexed]
    public int AcademicYearId { get; set; }

    /// <summary>Set on payment. Null while pending.</summary>
    [MaxLength(50)]
    public string? ReceiptNumber { get; set; }

    public decimal Amount { get; set; }

    public decimal PaidAmount { get; set; }

    public DateTime DueDate { get; set; }

    public DateTime? PaidDate { get; set; }

    /// <summary>Cash, Online, Cheque, DD</summary>
    [MaxLength(20)]
    public string? PaymentMode { get; set; }

    [MaxLength(50)]
    public string? ChequeNumber { get; set; }

    [MaxLength(100)]
    public string? BankName { get; set; }

    [MaxLength(100)]
    public string? TransactionReference { get; set; }

    /// <summary>Pending, Paid, Partial, Overdue, Waived</summary>
    [MaxLength(20)]
    public string Status { get; set; } = FeeStatus.Pending;

    /// <summary>1–12 for monthly fees; 0 for one-time / annual fees</summary>
    public int Month { get; set; }

    public int Year { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    public int? CollectedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}

public static class FeeStatus
{
    public const string Pending = "Pending";
    public const string Paid = "Paid";
    public const string Partial = "Partial";
    public const string Overdue = "Overdue";
    public const string Waived = "Waived";
}

public static class PaymentModes
{
    public const string Cash = "Cash";
    public const string UPI = "UPI";
    public const string BankTransfer = "Bank Transfer";
    public const string Cheque = "Cheque";

    public static readonly List<string> All = new() { Cash, UPI, BankTransfer, Cheque };

    public static bool RequiresReference(string? mode) =>
        mode == UPI || mode == BankTransfer;
}
