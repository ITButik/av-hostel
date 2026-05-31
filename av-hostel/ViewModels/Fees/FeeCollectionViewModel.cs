using System.Collections.ObjectModel;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Fees;

// ── DTOs ─────────────────────────────────────────────────────────────────────

public class StudentFeeItem
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string AdmissionNumber { get; set; } = string.Empty;
    public string ClassInfo { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public string AvatarColor { get; set; } = "#2563EB";
    public bool IsHostelResident { get; set; }
    public int AcademicYearId { get; set; }
    public int ClassGradeId { get; set; }
}

public class PendingFeeItem : ObservableObject
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool IsMonthly { get; set; }
    public bool IsHostelFee { get; set; }
    public int StructureId { get; set; }
    public decimal TotalDue { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal Pending { get; set; }
    public bool HasPending => Pending > 0;

    private bool _isSelected;
    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }

    public string PendingDisplay => $"₹{Pending:N0}";
    public string TotalDueDisplay => $"₹{TotalDue:N0}";
    public string TotalPaidDisplay => $"₹{TotalPaid:N0}";
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public class FeeCollectionViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private AcademicYear? _currentYear;

    private static readonly string[] AvatarColors =
        { "#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2" };

    public FeeCollectionViewModel(DatabaseService db)
    {
        _db = db;
        SearchResults = new ObservableCollection<StudentFeeItem>();
        PendingItems = new ObservableCollection<PendingFeeItem>();

        SearchCommand = new Command(async () => await SearchAsync());
        SelectStudentCommand = new Command<StudentFeeItem>(async item => await SelectStudentAsync(item));
        SelectPendingCommand = new Command<PendingFeeItem>(SelectPending);
        BackCommand = new Command(() => { if (CurrentStep > 1) { CurrentStep = 1; SelectedStudent = null; } else Shell.Current.GoToAsync(".."); });
        CollectCommand = new Command(async () => await CollectAsync(), () => !IsBusy);
    }

    public void PresetStudentId(int id) => _presetStudentId = id;
    private int _presetStudentId;

    // ── Commands ──────────────────────────────────────────────────────────────
    public ICommand SearchCommand { get; }
    public ICommand SelectStudentCommand { get; }
    public ICommand SelectPendingCommand { get; }
    public ICommand BackCommand { get; }
    public ICommand CollectCommand { get; }

    // ── Step management ───────────────────────────────────────────────────────
    private int _currentStep = 1;
    public int CurrentStep
    {
        get => _currentStep;
        set
        {
            SetProperty(ref _currentStep, value);
            OnPropertyChanged(nameof(IsStep1));
            OnPropertyChanged(nameof(IsStep2));
        }
    }
    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;

    // ── Step 1 ────────────────────────────────────────────────────────────────
    private string _searchText = string.Empty;
    public string SearchText { get => _searchText; set => SetProperty(ref _searchText, value); }

    public ObservableCollection<StudentFeeItem> SearchResults { get; }

    // ── Step 2 ────────────────────────────────────────────────────────────────
    private StudentFeeItem? _selectedStudent;
    public StudentFeeItem? SelectedStudent
    {
        get => _selectedStudent;
        set { SetProperty(ref _selectedStudent, value); OnPropertyChanged(nameof(HasSelectedStudent)); }
    }
    public bool HasSelectedStudent => _selectedStudent != null;

    private decimal _totalPending;
    public decimal TotalPending
    {
        get => _totalPending;
        set { SetProperty(ref _totalPending, value); OnPropertyChanged(nameof(TotalPendingDisplay)); }
    }
    public string TotalPendingDisplay => $"₹{TotalPending:N0}";

    public ObservableCollection<PendingFeeItem> PendingItems { get; }

    private PendingFeeItem? _selectedPending;
    public PendingFeeItem? SelectedPending
    {
        get => _selectedPending;
        set
        {
            _selectedPending?.let(p => p.IsSelected = false);
            SetProperty(ref _selectedPending, value);
            if (value != null)
            {
                value.IsSelected = true;
                CollectAmountText = value.Pending > 0 ? value.Pending.ToString("N2") : value.TotalDue.ToString("N2");
                SelectedCategoryId = value.CategoryId;
                StructureId = value.StructureId;
            }
        }
    }

    private int _selectedCategoryId;
    public int SelectedCategoryId { get => _selectedCategoryId; set => SetProperty(ref _selectedCategoryId, value); }

    private int _structureId;
    public int StructureId { get => _structureId; set => SetProperty(ref _structureId, value); }

    // ── Payment form ──────────────────────────────────────────────────────────
    private string _collectAmountText = string.Empty;
    public string CollectAmountText { get => _collectAmountText; set => SetProperty(ref _collectAmountText, value); }

    public List<string> PaymentModeOptions => PaymentModes.All;

    private string? _selectedMode = PaymentModes.Cash;
    public string? SelectedMode
    {
        get => _selectedMode;
        set
        {
            SetProperty(ref _selectedMode, value);
            OnPropertyChanged(nameof(IsReferenceRequired));
        }
    }
    public bool IsReferenceRequired => PaymentModes.RequiresReference(SelectedMode);

    private string? _transactionReference;
    public string? TransactionReference { get => _transactionReference; set => SetProperty(ref _transactionReference, value); }

    private string? _notes;
    public string? Notes { get => _notes; set => SetProperty(ref _notes, value); }

    private DateTime _paidDate = DateTime.Today;
    public DateTime PaidDate { get => _paidDate; set => SetProperty(ref _paidDate, value); }

    // ── Status ────────────────────────────────────────────────────────────────
    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); ((Command)CollectCommand).ChangeCanExecute(); }
    }
    public bool IsNotBusy => !IsBusy;

    private string? _statusMessage;
    public string? StatusMessage { get => _statusMessage; set { SetProperty(ref _statusMessage, value); OnPropertyChanged(nameof(HasError)); } }
    public bool HasError => !string.IsNullOrEmpty(StatusMessage);

    private bool _noPendingItems;
    public bool NoPendingItems { get => _noPendingItems; set => SetProperty(ref _noPendingItems, value); }

    // ── Init ──────────────────────────────────────────────────────────────────
    public async Task InitializeAsync()
    {
        _currentYear = await _db.GetCurrentAcademicYearAsync();
        if (_presetStudentId > 0)
        {
            var student = await _db.GetStudentAsync(_presetStudentId);
            if (student != null)
            {
                var item = BuildStudentItem(student, new Dictionary<int, string>());
                await SelectStudentAsync(item);
            }
        }
    }

    // ── Search ────────────────────────────────────────────────────────────────
    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchText)) return;
        IsBusy = true;
        try
        {
            var grades = new Dictionary<int, string>();
            if (_currentYear != null)
                foreach (var g in await _db.GetClassGradesAsync(_currentYear.Id))
                    grades[g.Id] = g.Name;

            var q = SearchText.Trim().ToLowerInvariant();
            var students = await _db.GetStudentsAsync(isActive: true);
            var filtered = students.Where(s =>
                s.FirstName.ToLowerInvariant().Contains(q) ||
                s.LastName.ToLowerInvariant().Contains(q) ||
                s.AdmissionNumber.ToLowerInvariant().Contains(q)).ToList();

            SearchResults.Clear();
            foreach (var s in filtered.Take(20))
                SearchResults.Add(BuildStudentItem(s, grades));
        }
        finally { IsBusy = false; }
    }

    private async Task SelectStudentAsync(StudentFeeItem item)
    {
        SelectedStudent = item;
        CurrentStep = 2;
        await LoadPendingItemsAsync(item);
    }

    private static StudentFeeItem BuildStudentItem(Student s, Dictionary<int, string> grades)
    {
        var colors = new[] { "#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2" };
        grades.TryGetValue(s.ClassGradeId, out var cls);
        return new StudentFeeItem
        {
            Id              = s.Id,
            FullName        = $"{s.FirstName} {s.LastName}".Trim(),
            AdmissionNumber = s.AdmissionNumber,
            ClassInfo       = cls ?? "—",
            Initials        = BuildInitials(s.FirstName, s.LastName),
            AvatarColor     = colors[Math.Abs((s.FirstName + s.LastName).GetHashCode()) % colors.Length],
            IsHostelResident = s.IsHostelResident,
            AcademicYearId  = s.AcademicYearId,
            ClassGradeId    = s.ClassGradeId
        };
    }

    // ── Pending breakdown ─────────────────────────────────────────────────────
    private async Task LoadPendingItemsAsync(StudentFeeItem student)
    {
        if (_currentYear == null) return;

        var categories = await _db.GetFeeCategoriesAsync(activeOnly: true);
        var structures = await _db.GetFeeStructuresAsync(_currentYear.Id, student.ClassGradeId);
        var transactions = await _db.GetFeeTransactionsAsync(
            studentId: student.Id, academicYearId: _currentYear.Id);

        var now = DateTime.Now;
        int monthsElapsed = (now.Year - _currentYear.StartDate.Year) * 12
                          + now.Month - _currentYear.StartDate.Month + 1;
        monthsElapsed = Math.Max(1, Math.Min(monthsElapsed, 12));

        PendingItems.Clear();
        foreach (var cat in categories)
        {
            if (cat.IsHostelFee && !student.IsHostelResident) continue;

            var structure = structures.FirstOrDefault(s =>
                                s.FeeCategoryId == cat.Id && s.ClassGradeId == student.ClassGradeId)
                         ?? structures.FirstOrDefault(s =>
                                s.FeeCategoryId == cat.Id && s.ClassGradeId == null);
            if (structure == null) continue;

            decimal totalDue = cat.IsMonthly
                ? structure.Amount * monthsElapsed
                : structure.Amount;

            decimal totalPaid = transactions
                .Where(t => t.FeeCategoryId == cat.Id)
                .Sum(t => t.PaidAmount);

            PendingItems.Add(new PendingFeeItem
            {
                CategoryId   = cat.Id,
                CategoryName = cat.Name,
                IsMonthly    = cat.IsMonthly,
                IsHostelFee  = cat.IsHostelFee,
                StructureId  = structure.Id,
                TotalDue     = totalDue,
                TotalPaid    = totalPaid,
                Pending      = Math.Max(0, totalDue - totalPaid)
            });
        }

        TotalPending = PendingItems.Sum(p => p.Pending);
        NoPendingItems = PendingItems.Count == 0;

        // Auto-select first pending item
        var first = PendingItems.FirstOrDefault(p => p.HasPending);
        if (first != null) SelectPending(first);
    }

    private void SelectPending(PendingFeeItem item)
    {
        foreach (var p in PendingItems) p.IsSelected = false;
        item.IsSelected = true;
        _selectedPending = item;
        OnPropertyChanged(nameof(SelectedPending));
        CollectAmountText = item.Pending > 0 ? item.Pending.ToString("N2") : item.TotalDue.ToString("N2");
        SelectedCategoryId = item.CategoryId;
        StructureId = item.StructureId;
    }

    // ── Collect ───────────────────────────────────────────────────────────────
    private async Task CollectAsync()
    {
        StatusMessage = null;

        if (SelectedStudent == null) { StatusMessage = "No student selected."; return; }
        if (SelectedCategoryId == 0) { StatusMessage = "Please select a fee type."; return; }
        if (!decimal.TryParse(CollectAmountText, out var amount) || amount <= 0)
        {
            StatusMessage = "Please enter a valid amount.";
            return;
        }
        if (string.IsNullOrWhiteSpace(SelectedMode))
        {
            StatusMessage = "Please select a payment mode.";
            return;
        }
        if (PaymentModes.RequiresReference(SelectedMode) && string.IsNullOrWhiteSpace(TransactionReference))
        {
            StatusMessage = $"Transaction reference is required for {SelectedMode}.";
            return;
        }

        IsBusy = true;
        try
        {
            var yearName = _currentYear?.Name ?? DateTime.Now.Year.ToString();
            var receipt = _db.GenerateReceiptNumber(yearName);

            var pending = _selectedPending;
            var totalDue = pending?.TotalDue ?? amount;
            var status = amount >= totalDue - (pending?.TotalPaid ?? 0)
                ? FeeStatus.Paid
                : FeeStatus.Partial;

            var tx = new FeeTransaction
            {
                StudentId            = SelectedStudent.Id,
                FeeCategoryId        = SelectedCategoryId,
                AcademicYearId       = _currentYear?.Id ?? 0,
                ReceiptNumber        = receipt,
                Amount               = totalDue,
                PaidAmount           = amount,
                Status               = status,
                PaymentMode          = SelectedMode,
                TransactionReference = TransactionReference?.Trim(),
                Notes                = Notes?.Trim(),
                DueDate              = DateTime.Today,
                PaidDate             = PaidDate,
                Month                = PaidDate.Month,
                Year                 = PaidDate.Year,
                CollectedByUserId    = 1,
                CreatedAt            = DateTime.Now
            };

            await _db.SaveFeeTransactionAsync(tx);
            await Shell.Current.GoToAsync($"feereceipt?transactionId={tx.Id}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Collection failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private static string BuildInitials(string first, string last)
    {
        var a = first.Length > 0 ? first[0].ToString().ToUpperInvariant() : "";
        var b = last.Length > 0 ? last[0].ToString().ToUpperInvariant() : "";
        return $"{a}{b}";
    }
}

// extension helper
file static class Extensions
{
    public static void let<T>(this T? obj, Action<T> action) where T : class
    {
        if (obj != null) action(obj);
    }
}
