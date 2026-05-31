using av_hostel.Models;
using av_hostel.Services;
using System.Windows.Input;

namespace av_hostel.ViewModels.Fees;

public class FeeReceiptViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private int _transactionId;

    public FeeReceiptViewModel(DatabaseService db)
    {
        _db = db;
        ShareCommand = new Command(async () => await ShareAsync());
        DoneCommand = new Command(async () => await Shell.Current.GoToAsync("//fees"));
    }

    public void SetTransactionId(int id) => _transactionId = id;

    public ICommand ShareCommand { get; }
    public ICommand DoneCommand { get; }

    // ── Display fields ────────────────────────────────────────────────────────

    private string _schoolName = string.Empty;
    public string SchoolName { get => _schoolName; set => SetProperty(ref _schoolName, value); }

    private string _schoolAddress = string.Empty;
    public string SchoolAddress { get => _schoolAddress; set => SetProperty(ref _schoolAddress, value); }

    private string _receiptNumber = string.Empty;
    public string ReceiptNumber { get => _receiptNumber; set => SetProperty(ref _receiptNumber, value); }

    private string _studentName = string.Empty;
    public string StudentName { get => _studentName; set => SetProperty(ref _studentName, value); }

    private string _admissionNumber = string.Empty;
    public string AdmissionNumber { get => _admissionNumber; set => SetProperty(ref _admissionNumber, value); }

    private string _className = string.Empty;
    public string ClassName { get => _className; set => SetProperty(ref _className, value); }

    private string _academicYear = string.Empty;
    public string AcademicYear { get => _academicYear; set => SetProperty(ref _academicYear, value); }

    private string _feeCategoryName = string.Empty;
    public string FeeCategoryName { get => _feeCategoryName; set => SetProperty(ref _feeCategoryName, value); }

    private string _amountDisplay = string.Empty;
    public string AmountDisplay { get => _amountDisplay; set => SetProperty(ref _amountDisplay, value); }

    private string _paidAmountDisplay = string.Empty;
    public string PaidAmountDisplay { get => _paidAmountDisplay; set => SetProperty(ref _paidAmountDisplay, value); }

    private string _balanceDisplay = string.Empty;
    public string BalanceDisplay { get => _balanceDisplay; set => SetProperty(ref _balanceDisplay, value); }

    private bool _hasBalance;
    public bool HasBalance { get => _hasBalance; set => SetProperty(ref _hasBalance, value); }

    private string _status = string.Empty;
    public string Status { get => _status; set => SetProperty(ref _status, value); }

    private string _paymentMode = string.Empty;
    public string PaymentMode { get => _paymentMode; set => SetProperty(ref _paymentMode, value); }

    private string _transactionReference = string.Empty;
    public string TransactionReference { get => _transactionReference; set => SetProperty(ref _transactionReference, value); }

    private bool _hasReference;
    public bool HasReference { get => _hasReference; set => SetProperty(ref _hasReference, value); }

    private string _paidDate = string.Empty;
    public string PaidDate { get => _paidDate; set => SetProperty(ref _paidDate, value); }

    private string _collectedBy = string.Empty;
    public string CollectedBy { get => _collectedBy; set => SetProperty(ref _collectedBy, value); }

    private string _notes = string.Empty;
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }

    private bool _hasNotes;
    public bool HasNotes { get => _hasNotes; set => SetProperty(ref _hasNotes, value); }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;

    // ── Load ──────────────────────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        if (_transactionId == 0) return;
        IsBusy = true;
        try
        {
            var tx = await _db.GetFeeTransactionAsync(_transactionId);
            if (tx == null) return;

            var school   = await _db.GetSchoolAsync();
            var student  = await _db.GetStudentAsync(tx.StudentId);
            var years    = await _db.GetAcademicYearsAsync();
            var year     = years.FirstOrDefault(y => y.Id == tx.AcademicYearId);
            var cats     = await _db.GetFeeCategoriesAsync(activeOnly: false);
            var cat      = cats.FirstOrDefault(c => c.Id == tx.FeeCategoryId);
            var collector = tx.CollectedByUserId.HasValue
                ? await _db.GetUserAsync(tx.CollectedByUserId.Value)
                : null;

            string? className = null;
            if (student != null && year != null)
            {
                var grades = await _db.GetClassGradesAsync(year.Id);
                className = grades.FirstOrDefault(g => g.Id == student.ClassGradeId)?.Name;
            }

            SchoolName       = school?.Name ?? "AV Hostel";
            SchoolAddress    = new[] { school?.Address, school?.City, school?.State }
                                 .Where(p => !string.IsNullOrWhiteSpace(p))
                                 is var parts && parts.Any()
                                 ? string.Join(", ", parts) : string.Empty;
            ReceiptNumber    = tx.ReceiptNumber ?? "—";
            StudentName      = student != null ? $"{student.FirstName} {student.LastName}" : "—";
            AdmissionNumber  = student?.AdmissionNumber ?? "—";
            ClassName        = className ?? "—";
            AcademicYear     = year?.Name ?? "—";
            FeeCategoryName  = cat?.Name ?? "—";
            AmountDisplay    = $"₹{tx.Amount:N2}";
            PaidAmountDisplay = $"₹{tx.PaidAmount:N2}";
            var bal = tx.Amount - tx.PaidAmount;
            BalanceDisplay   = $"₹{bal:N2}";
            HasBalance       = bal > 0;
            Status           = tx.Status;
            PaymentMode      = tx.PaymentMode ?? "—";
            TransactionReference = tx.TransactionReference ?? string.Empty;
            HasReference     = !string.IsNullOrEmpty(tx.TransactionReference);
            PaidDate         = tx.PaidDate?.ToString("dd MMM yyyy, hh:mm tt") ?? "—";
            CollectedBy      = collector?.Name ?? "Admin";
            Notes            = tx.Notes ?? string.Empty;
            HasNotes         = !string.IsNullOrEmpty(tx.Notes);
        }
        finally { IsBusy = false; }
    }

    // ── Share ─────────────────────────────────────────────────────────────────

    private async Task ShareAsync()
    {
        var text = $"""
            RECEIPT — {SchoolName}
            {ReceiptNumber}
            ────────────────────────
            Student : {StudentName}
            Adm. No : {AdmissionNumber}
            Class   : {ClassName}
            Session : {AcademicYear}
            ────────────────────────
            Fee Type: {FeeCategoryName}
            Total   : {AmountDisplay}
            Paid    : {PaidAmountDisplay}
            Balance : {BalanceDisplay}
            ────────────────────────
            Mode    : {PaymentMode}
            {(HasReference ? $"Ref     : {TransactionReference}" : "")}
            Date    : {PaidDate}
            By      : {CollectedBy}
            ────────────────────────
            Status  : {Status}
            """;

        await Share.RequestAsync(new ShareTextRequest
        {
            Text  = text,
            Title = $"Receipt {ReceiptNumber}"
        });
    }
}
