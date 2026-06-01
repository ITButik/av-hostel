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
        RecentTransactions = new ObservableCollection<FeeTransactionDisplayItem>();
        CollectFeeCommand  = new Command(async () => await Shell.Current.GoToAsync("feecollection"));
        OpenReceiptCommand = new Command<FeeTransactionDisplayItem>(async item =>
            await Shell.Current.GoToAsync($"feereceipt?transactionId={item.Id}"));
    }

    public ICommand CollectFeeCommand  { get; }
    public ICommand OpenReceiptCommand { get; }

    // ── Dashboard stats ───────────────────────────────────────────────────────

    private string _todayCollection = "₹0";
    public string TodayCollection { get => _todayCollection; set => SetProperty(ref _todayCollection, value); }

    private string _monthCollection = "₹0";
    public string MonthCollection { get => _monthCollection; set => SetProperty(ref _monthCollection, value); }

    private string _totalPending = "₹0";
    public string TotalPending { get => _totalPending; set => SetProperty(ref _totalPending, value); }

    private string _defaulterCount = "0";
    public string DefaulterCount { get => _defaulterCount; set => SetProperty(ref _defaulterCount, value); }

    // ── Transactions list ─────────────────────────────────────────────────────

    public ObservableCollection<FeeTransactionDisplayItem> RecentTransactions { get; }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;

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

            var todayTask   = _db.GetTodayCollectionAsync(year.Id);
            var monthTask   = _db.GetMonthCollectionAsync(year.Id);
            var pendingTask = _db.GetTotalPendingFeeAsync(year.Id);
            var defTask     = _db.GetDefaulterCountAsync(year.Id);
            await Task.WhenAll(todayTask, monthTask, pendingTask, defTask);

            TodayCollection = FormatAmount(todayTask.Result);
            MonthCollection = FormatAmount(monthTask.Result);
            TotalPending    = FormatAmount(pendingTask.Result);
            DefaulterCount  = defTask.Result.ToString();

            var categories = (await _db.GetFeeCategoriesAsync(activeOnly: false)).ToDictionary(c => c.Id);
            var txns       = await _db.GetFeeTransactionsAsync(academicYearId: year.Id);
            var students   = (await _db.GetStudentsAsync()).ToDictionary(st => st.Id);

            // Group by receipt number — one row per receipt
            var groups = txns
                .GroupBy(t => string.IsNullOrEmpty(t.ReceiptNumber)
                    ? $"__no_rcpt_{t.Id}"
                    : t.ReceiptNumber)
                .OrderByDescending(g => g.Max(t => t.PaidDate ?? t.DueDate))
                .Take(50);

            RecentTransactions.Clear();
            foreach (var grp in groups)
            {
                var first = grp.OrderBy(t => t.Id).First();
                students.TryGetValue(first.StudentId, out var stu);

                var catNames = grp
                    .Select(t => { categories.TryGetValue(t.FeeCategoryId, out var c); return c?.Name ?? "?"; })
                    .Distinct()
                    .ToList();
                string catDisplay = catNames.Count switch
                {
                    1 => catNames[0],
                    2 => $"{catNames[0]}, {catNames[1]}",
                    _ => $"{catNames[0]}, {catNames[1]} +{catNames.Count - 2}"
                };

                RecentTransactions.Add(new FeeTransactionDisplayItem
                {
                    Id              = first.Id,
                    StudentName     = stu != null ? $"{stu.FirstName} {stu.LastName}" : "—",
                    AdmissionNumber = stu?.AdmissionNumber ?? "—",
                    CategoryName    = catDisplay,
                    Amount          = grp.Sum(t => t.Amount),
                    PaidAmount      = grp.Sum(t => t.PaidAmount),
                    Status          = first.Status,
                    ReceiptNumber   = first.ReceiptNumber ?? "—",
                    DateDisplay     = (first.PaidDate ?? first.DueDate).ToString("dd MMM yyyy")
                });
            }
            IsTransactionsEmpty = RecentTransactions.Count == 0;
        }
        finally { IsBusy = false; }
    }

    private static string FormatAmount(decimal amount) =>
        amount >= 100000 ? $"₹{amount / 100000:F1}L"
        : amount >= 1000  ? $"₹{amount / 1000:F1}K"
        : $"₹{amount:N0}";
}
