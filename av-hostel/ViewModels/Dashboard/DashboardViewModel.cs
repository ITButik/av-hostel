using System.Windows.Input;
using av_hostel.Services;

namespace av_hostel.ViewModels.Dashboard;

public class DashboardViewModel : ObservableObject
{
    private readonly DatabaseService _db;

    public DashboardViewModel()
    {
        _db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();

        NewAdmissionCommand = new Command(async () =>
            await Shell.Current.GoToAsync("studentadmission"));
        CollectFeeCommand = new Command(async () =>
            await Shell.Current.GoToAsync("feecollection"));
        AllotRoomCommand = new Command(async () =>
            await Shell.Current.GoToAsync("allocationform"));
        RefreshCommand = new Command(async () => await LoadAsync());
        ToggleMaskCommand = new Command(() => IsFeeMasked = !IsFeeMasked);

        // Restore saved preference
        _isFeeMasked = Preferences.Default.Get("dashboard_fees_masked", false);
    }

    public ICommand NewAdmissionCommand { get; }
    public ICommand CollectFeeCommand   { get; }
    public ICommand AllotRoomCommand    { get; }
    public ICommand RefreshCommand      { get; }
    public ICommand ToggleMaskCommand   { get; }

    // ── Header ────────────────────────────────────────────────────────────────

    private string _schoolName = "Dashboard";
    public string SchoolName { get => _schoolName; set => SetProperty(ref _schoolName, value); }

    private string _currentDate = DateTime.Now.ToString("dddd, dd MMMM yyyy");
    public string CurrentDate { get => _currentDate; set => SetProperty(ref _currentDate, value); }

    private string _currentSession = "";
    public string CurrentSession { get => _currentSession; set => SetProperty(ref _currentSession, value); }

    private bool _isLoading;
    public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }

    // ── Student stats ─────────────────────────────────────────────────────────

    private int _totalStudents;
    public int TotalStudents { get => _totalStudents; set => SetProperty(ref _totalStudents, value); }

    private int _hostellers;
    public int Hostellers { get => _hostellers; set => SetProperty(ref _hostellers, value); }

    private int _dayScholars;
    public int DayScholars { get => _dayScholars; set => SetProperty(ref _dayScholars, value); }

    private int _newThisMonth;
    public int NewThisMonth { get => _newThisMonth; set => SetProperty(ref _newThisMonth, value); }

    // ── Hostel stats ──────────────────────────────────────────────────────────

    private int _totalRooms;
    public int TotalRooms { get => _totalRooms; set => SetProperty(ref _totalRooms, value); }

    private int _totalBeds;
    public int TotalBeds { get => _totalBeds; set => SetProperty(ref _totalBeds, value); }

    private int _occupiedBeds;
    public int OccupiedBeds { get => _occupiedBeds; set => SetProperty(ref _occupiedBeds, value); }

    private int _vacantBeds;
    public int VacantBeds { get => _vacantBeds; set => SetProperty(ref _vacantBeds, value); }

    private string _occupancyPercent = "0%";
    public string OccupancyPercent { get => _occupancyPercent; set => SetProperty(ref _occupancyPercent, value); }

    // "15/45" format for the dashboard tile
    public string OccupiedBedsDisplay => $"{_occupiedBeds}/{_totalBeds}";

    // ── Fee stats ─────────────────────────────────────────────────────────────

    private bool _isFeeMasked;
    public bool IsFeeMasked
    {
        get => _isFeeMasked;
        set
        {
            SetProperty(ref _isFeeMasked, value);
            Preferences.Default.Set("dashboard_fees_masked", value);
            OnPropertyChanged(nameof(MaskButtonText));
            NotifyFeeDisplays();
        }
    }

    public string MaskButtonText => IsFeeMasked ? "Show" : "Hide";

    private string _todayCollection = "₹0";
    public string TodayCollection
    {
        get => _todayCollection;
        set { SetProperty(ref _todayCollection, value); OnPropertyChanged(nameof(TodayCollectionDisplay)); }
    }

    private string _monthCollection = "₹0";
    public string MonthCollection
    {
        get => _monthCollection;
        set { SetProperty(ref _monthCollection, value); OnPropertyChanged(nameof(MonthCollectionDisplay)); }
    }

    private string _totalPending = "₹0";
    public string TotalPending
    {
        get => _totalPending;
        set { SetProperty(ref _totalPending, value); OnPropertyChanged(nameof(TotalPendingDisplay)); }
    }

    private int _defaulterCount;
    public int DefaulterCount
    {
        get => _defaulterCount;
        set { SetProperty(ref _defaulterCount, value); OnPropertyChanged(nameof(DefaulterCountDisplay)); }
    }

    // Masked-or-real display values
    private const string Mask = "••••";
    public string TodayCollectionDisplay  => IsFeeMasked ? Mask : TodayCollection;
    public string MonthCollectionDisplay  => IsFeeMasked ? Mask : MonthCollection;
    public string TotalPendingDisplay     => IsFeeMasked ? Mask : TotalPending;
    public string DefaulterCountDisplay   => IsFeeMasked ? "•••" : DefaulterCount.ToString();

    private void NotifyFeeDisplays()
    {
        OnPropertyChanged(nameof(TodayCollectionDisplay));
        OnPropertyChanged(nameof(MonthCollectionDisplay));
        OnPropertyChanged(nameof(TotalPendingDisplay));
        OnPropertyChanged(nameof(DefaulterCountDisplay));
    }

    // ── Load ──────────────────────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        IsLoading = true;
        CurrentDate = DateTime.Now.ToString("dddd, dd MMMM yyyy");
        try
        {
            var school = await _db.GetSchoolAsync();

            // First launch: school not yet configured — show the welcome/setup screen
            if (string.IsNullOrWhiteSpace(school?.Name))
            {
                await Shell.Current.GoToAsync("firstlaunch");
                return;
            }

            SchoolName = school.Name;

            var year = await _db.GetCurrentAcademicYearAsync();
            if (year == null) return;

            CurrentSession = year.Name;

            var t1  = _db.GetStudentCountAsync(year.Id);
            var t2  = _db.GetHostellerCountAsync(year.Id);
            var t3  = _db.GetDayScholarCountAsync(year.Id);
            var t4  = _db.GetNewAdmissionsThisMonthAsync(year.Id);
            var t5  = _db.GetTotalRoomCountAsync();
            var t6  = _db.GetTotalBedCapacityAsync();
            var t7  = _db.GetOccupiedBedsTotalAsync();
            var t8  = _db.GetTodayCollectionAsync(year.Id);
            var t9  = _db.GetMonthCollectionAsync(year.Id);

            await Task.WhenAll(t1, t2, t3, t4, t5, t6, t7, t8, t9);

            TotalStudents = t1.Result;
            Hostellers    = t2.Result;
            DayScholars   = t3.Result;
            NewThisMonth  = t4.Result;

            TotalRooms    = t5.Result;
            TotalBeds    = t6.Result;
            OccupiedBeds = t7.Result;
            VacantBeds   = Math.Max(0, TotalBeds - OccupiedBeds);
            OccupancyPercent = TotalBeds > 0 ? $"{OccupiedBeds * 100 / TotalBeds}%" : "0%";
            OnPropertyChanged(nameof(OccupiedBedsDisplay));

            TodayCollection = FormatAmount(t8.Result);
            MonthCollection = FormatAmount(t9.Result);

            var (pending, defaulters) = await _db.GetPendingStatsAsync(year.Id);
            TotalPending   = FormatAmount(pending);
            DefaulterCount = defaulters;
        }
        finally
        {
            IsLoading = false;
        }
    }

    private static string FormatAmount(decimal amount)
    {
        if (amount >= 100000) return $"₹{amount / 100000:F1}L";
        if (amount >= 1000)   return $"₹{amount / 1000:F1}K";
        return $"₹{amount:N0}";
    }
}
