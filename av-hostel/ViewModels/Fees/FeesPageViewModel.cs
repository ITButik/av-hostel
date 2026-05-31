using System.Collections.ObjectModel;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Fees;

// ── Display DTOs ──────────────────────────────────────────────────────────────

public class FeeStructureDisplayItem
{
    public int Id { get; set; }
    public int FeeCategoryId { get; set; }
    public int AcademicYearId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public bool IsMonthly { get; set; }
    public bool IsHostelFee { get; set; }
    public string ClassName { get; set; } = "All Classes";
    public decimal Amount { get; set; }
    public int DueDayOfMonth { get; set; }
    public bool IsLocked { get; set; }
    public bool IsEditable => !IsLocked;
    public bool IsActive { get; set; }
    public string AmountDisplay => $"₹{Amount:N0}";
    public string DueDisplay => IsMonthly ? $"Due: {DueDayOfMonth}{DueSuffix(DueDayOfMonth)}" : "One-time";
    private static string DueSuffix(int d) => d switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" };
}

public class FeeTransactionDisplayItem
{
    public int Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string AdmissionNumber { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ReceiptNumber { get; set; } = string.Empty;
    public string DateDisplay { get; set; } = string.Empty;
    public string AmountDisplay => $"₹{Amount:N0}";
    public string PaidDisplay => $"₹{PaidAmount:N0}";
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public class FeesPageViewModel : ObservableObject
{
    private readonly DatabaseService _db;

    public FeesPageViewModel(DatabaseService db)
    {
        _db = db;
        FeeStructures = new ObservableCollection<FeeStructureDisplayItem>();
        RecentTransactions = new ObservableCollection<FeeTransactionDisplayItem>();

        CollectFeeCommand = new Command(async () =>
            await Shell.Current.GoToAsync("feecollection"));
        AddStructureCommand = new Command(async () =>
            await Shell.Current.GoToAsync("feestructureform"));
        EditStructureCommand = new Command<FeeStructureDisplayItem>(async item =>
            await Shell.Current.GoToAsync($"feestructureform?structureId={item.Id}"));
        OpenReceiptCommand = new Command<FeeTransactionDisplayItem>(async item =>
            await Shell.Current.GoToAsync($"feereceipt?transactionId={item.Id}"));
        TabCommand = new Command<string>(t =>
        {
            SelectedTab = t;
            OnPropertyChanged(nameof(IsStructuresTab));
            OnPropertyChanged(nameof(IsTransactionsTab));
        });
    }

    public ICommand CollectFeeCommand { get; }
    public ICommand AddStructureCommand { get; }
    public ICommand EditStructureCommand { get; }
    public ICommand OpenReceiptCommand { get; }
    public ICommand TabCommand { get; }

    // ── Dashboard stats ───────────────────────────────────────────────────────

    private string _todayCollection = "₹0";
    public string TodayCollection { get => _todayCollection; set => SetProperty(ref _todayCollection, value); }

    private string _monthCollection = "₹0";
    public string MonthCollection { get => _monthCollection; set => SetProperty(ref _monthCollection, value); }

    private string _totalPending = "₹0";
    public string TotalPending { get => _totalPending; set => SetProperty(ref _totalPending, value); }

    private string _defaulterCount = "0";
    public string DefaulterCount { get => _defaulterCount; set => SetProperty(ref _defaulterCount, value); }

    // ── Tab state ─────────────────────────────────────────────────────────────

    private string _selectedTab = "Structures";
    public string SelectedTab { get => _selectedTab; set => SetProperty(ref _selectedTab, value); }
    public bool IsStructuresTab => SelectedTab == "Structures";
    public bool IsTransactionsTab => SelectedTab == "Transactions";

    // ── Lists ─────────────────────────────────────────────────────────────────

    public ObservableCollection<FeeStructureDisplayItem> FeeStructures { get; }
    public ObservableCollection<FeeTransactionDisplayItem> RecentTransactions { get; }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;

    private bool _isStructuresEmpty;
    public bool IsStructuresEmpty { get => _isStructuresEmpty; set => SetProperty(ref _isStructuresEmpty, value); }

    private bool _isTransactionsEmpty;
    public bool IsTransactionsEmpty { get => _isTransactionsEmpty; set => SetProperty(ref _isTransactionsEmpty, value); }

    // ── Load ──────────────────────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var year = await _db.GetCurrentAcademicYearAsync();
            if (year == null) return;

            // Dashboard stats (parallel)
            var todayTask   = _db.GetTodayCollectionAsync(year.Id);
            var monthTask   = _db.GetMonthCollectionAsync(year.Id);
            var pendingTask = _db.GetTotalPendingFeeAsync(year.Id);
            var defTask     = _db.GetDefaulterCountAsync(year.Id);
            await Task.WhenAll(todayTask, monthTask, pendingTask, defTask);

            TodayCollection = FormatAmount(todayTask.Result);
            MonthCollection = FormatAmount(monthTask.Result);
            TotalPending    = FormatAmount(pendingTask.Result);
            DefaulterCount  = defTask.Result.ToString();

            // Fee structures
            var categories = (await _db.GetFeeCategoriesAsync(activeOnly: false)).ToDictionary(c => c.Id);
            var grades = (await _db.GetClassGradesAsync(year.Id)).ToDictionary(g => g.Id);
            var structures = await _db.GetFeeStructuresAsync(year.Id);

            FeeStructures.Clear();
            foreach (var s in structures)
            {
                categories.TryGetValue(s.FeeCategoryId, out var cat);
                var isLocked = s.IsLocked || await _db.HasPaidTransactionsForCategoryAsync(s.FeeCategoryId, s.AcademicYearId);
                FeeStructures.Add(new FeeStructureDisplayItem
                {
                    Id             = s.Id,
                    FeeCategoryId  = s.FeeCategoryId,
                    AcademicYearId = s.AcademicYearId,
                    CategoryName   = cat?.Name ?? "—",
                    IsMonthly      = cat?.IsMonthly ?? false,
                    IsHostelFee    = cat?.IsHostelFee ?? false,
                    ClassName      = s.ClassGradeId.HasValue && grades.TryGetValue(s.ClassGradeId.Value, out var g)
                                        ? g.Name : "All Classes",
                    Amount         = s.Amount,
                    DueDayOfMonth  = s.DueDayOfMonth,
                    IsLocked       = isLocked,
                    IsActive       = s.IsActive
                });
            }
            IsStructuresEmpty = FeeStructures.Count == 0;

            // Recent transactions (last 20)
            var txns = await _db.GetFeeTransactionsAsync(academicYearId: year.Id);
            var students = (await _db.GetStudentsAsync()).ToDictionary(st => st.Id);
            RecentTransactions.Clear();
            foreach (var t in txns.Take(20))
            {
                students.TryGetValue(t.StudentId, out var stu);
                categories.TryGetValue(t.FeeCategoryId, out var tCat);
                RecentTransactions.Add(new FeeTransactionDisplayItem
                {
                    Id             = t.Id,
                    StudentName    = stu != null ? $"{stu.FirstName} {stu.LastName}" : "—",
                    AdmissionNumber = stu?.AdmissionNumber ?? "—",
                    CategoryName   = tCat?.Name ?? "—",
                    Amount         = t.Amount,
                    PaidAmount     = t.PaidAmount,
                    Status         = t.Status,
                    ReceiptNumber  = t.ReceiptNumber ?? "—",
                    DateDisplay    = t.PaidDate?.ToString("dd MMM yyyy") ?? t.DueDate.ToString("dd MMM yyyy")
                });
            }
            IsTransactionsEmpty = RecentTransactions.Count == 0;
        }
        finally { IsBusy = false; }
    }

    private static string FormatAmount(decimal amount) =>
        amount >= 100000 ? $"₹{amount / 1000:N1}K"
        : amount >= 1000  ? $"₹{amount:N0}"
        : $"₹{amount:N0}";
}
