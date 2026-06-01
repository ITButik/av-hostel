using System.Collections.ObjectModel;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;
using SchoolInfo = av_hostel.Models.School;

namespace av_hostel.ViewModels.Reports;

// ── DTOs ──────────────────────────────────────────────────────────────────────

public class StudentReportRow
{
    public int    No             { get; set; }
    public string AdmissionNo   { get; set; } = "";
    public string Name          { get; set; } = "";
    public string Gender        { get; set; } = "";
    public string ClassSection  { get; set; } = "";
    public string HostelStatus  { get; set; } = "";
    public bool   IsHosteller   { get; set; }
    public string Phone         { get; set; } = "";
    public string FatherName    { get; set; } = "";
    public string FatherPhone   { get; set; } = "";
    public string AdmissionDate { get; set; } = "";
}

public class FeeCollectionRow
{
    public int    No          { get; set; }
    public string ReceiptNo   { get; set; } = "";
    public string Date        { get; set; } = "";
    public string StudentName { get; set; } = "";
    public string ClassInfo   { get; set; } = "";
    public string Category    { get; set; } = "";
    public string Amount      { get; set; } = "";
    public string Mode        { get; set; } = "";
}

public class PendingFeeRow
{
    public int    No          { get; set; }
    public string AdmissionNo { get; set; } = "";
    public string Name        { get; set; } = "";
    public string ClassSection{ get; set; } = "";
    public string HostelStatus{ get; set; } = "";
    public string TuitionDue  { get; set; } = "₹0";
    public string HostelDue   { get; set; } = "₹0";
    public string MiscDue     { get; set; } = "₹0";
    public string TotalDue    { get; set; } = "₹0";
    public decimal TotalAmount{ get; set; }
}

public class RoomOccupancyRow
{
    public int    No              { get; set; }
    public string RoomNo          { get; set; } = "";
    public string FloorDisplay    { get; set; } = "";
    public string RoomType        { get; set; } = "";
    public int    Capacity        { get; set; }
    public int    Occupied        { get; set; }
    public int    Vacant          { get; set; }
    public string OccupancyDisplay{ get; set; } = "";
    public string OccupantNames   { get; set; } = "—";
    public bool   HasOccupants    { get; set; }
    public bool   IsFull          { get; set; }
}

public class AllotmentRow
{
    public int    No           { get; set; }
    public string RoomNo       { get; set; } = "";
    public string FloorDisplay { get; set; } = "";
    public string BedNo        { get; set; } = "";
    public string StudentName  { get; set; } = "";
    public string AdmissionNo  { get; set; } = "";
    public string ClassSection { get; set; } = "";
    public string AllotmentDate{ get; set; } = "";
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public class ReportsPageViewModel : ObservableObject
{
    private const string RptStudents      = "Students";
    private const string RptFeeCollection = "FeeCollection";
    private const string RptPending       = "PendingFees";
    private const string RptRooms         = "RoomOccupancy";
    private const string RptAllotments    = "Allotments";

    private readonly DatabaseService _db;
    private List<AcademicYear> _sessions   = new();
    private List<ClassGrade>   _allGrades  = new();
    private List<Section>      _allSections= new();
    private List<int>          _floorNums  = new();
    private SchoolInfo?        _school;

    public ReportsPageViewModel()
    {
        _db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();

        StudentRows   = new ObservableCollection<StudentReportRow>();
        FeeCollRows   = new ObservableCollection<FeeCollectionRow>();
        PendingRows   = new ObservableCollection<PendingFeeRow>();
        RoomRows      = new ObservableCollection<RoomOccupancyRow>();
        AllotmentRows = new ObservableCollection<AllotmentRow>();

        SelectReportCommand = new Command<string>(r =>
        {
            SelectedReport = r;
            WasRun         = false;
            HasResults     = false;
            IsNoResults    = false;
            NotifyResultVisibility();
        });

        SelectDateRangeCommand = new Command<string>(r =>
        {
            _isChipSyncingDates = true;
            SelectedDateRange = r;
            if (r != "Custom")          // Quick-select: sync the date pickers
            {
                var (from, to) = ChipDateRange(r);
                FromDate = from;
                ToDate   = to;
            }
            // "Custom": keep whatever dates the pickers already show
            _isChipSyncingDates = false;
        });

        GenerateCommand = new Command(async () => await GenerateAsync(), () => !IsRunning);
        ShareCommand    = new Command(async () => await ShareAsync(),    () => HasResults && !IsRunning);
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand SelectReportCommand   { get; }
    public ICommand SelectDateRangeCommand { get; }
    public ICommand GenerateCommand       { get; }
    public ICommand ShareCommand          { get; }

    // ── Date-range filter (Fee Collection) ────────────────────────────────────

    private bool     _isChipSyncingDates;
    private string   _selectedDateRange = "This Month";
    private DateTime _fromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime _toDate   = DateTime.Today;

    public string SelectedDateRange
    {
        get => _selectedDateRange;
        set
        {
            SetProperty(ref _selectedDateRange, value);
            NotifyRangeProps();
        }
    }

    private void NotifyRangeProps()
    {
        OnPropertyChanged(nameof(IsRangeToday));
        OnPropertyChanged(nameof(IsRangeYesterday));
        OnPropertyChanged(nameof(IsRangeThisWeek));
        OnPropertyChanged(nameof(IsRangeThisMonth));
        OnPropertyChanged(nameof(IsRangeCustom));
        OnPropertyChanged(nameof(ShowDatePickers));
        OnPropertyChanged(nameof(ShowDateLabel));
        OnPropertyChanged(nameof(DateRangeLabel));
    }

    public DateTime FromDate
    {
        get => _fromDate;
        set
        {
            SetProperty(ref _fromDate, value);
            OnPropertyChanged(nameof(DateRangeLabel));
            if (!_isChipSyncingDates)
            {
                _selectedDateRange = "Custom";
                NotifyRangeProps();
            }
        }
    }

    public DateTime ToDate
    {
        get => _toDate;
        set
        {
            SetProperty(ref _toDate, value);
            OnPropertyChanged(nameof(DateRangeLabel));
            if (!_isChipSyncingDates)
            {
                _selectedDateRange = "Custom";
                NotifyRangeProps();
            }
        }
    }

    public bool IsRangeToday     => SelectedDateRange == "Today";
    public bool IsRangeYesterday => SelectedDateRange == "Yesterday";
    public bool IsRangeThisWeek  => SelectedDateRange == "This Week";
    public bool IsRangeThisMonth => SelectedDateRange == "This Month";
    public bool IsRangeCustom    => SelectedDateRange == "Custom";

    // Show date pickers only when Custom is selected
    public bool ShowDatePickers => IsRangeCustom;

    // Show read-only label when a quick-select chip is active (not Custom)
    public bool ShowDateLabel   => !IsRangeCustom;

    public string DateRangeLabel
    {
        get
        {
            if (IsRangeToday)     return $"Today  ({_fromDate:dd MMM yyyy})";
            if (IsRangeYesterday) return $"Yesterday  ({_fromDate:dd MMM yyyy})";
            return $"{_fromDate:dd MMM yyyy}  →  {_toDate:dd MMM yyyy}";
        }
    }

    private static (DateTime From, DateTime To) ChipDateRange(string chip)
    {
        var today = DateTime.Today;
        return chip switch
        {
            "Today"      => (today, today),
            "Yesterday"  => (today.AddDays(-1), today.AddDays(-1)),
            "This Week"  => (today.AddDays(-(int)today.DayOfWeek), today),
            "This Month" => (new DateTime(today.Year, today.Month, 1), today),
            _            => (today.AddMonths(-1), today)
        };
    }

    // ── Report type ───────────────────────────────────────────────────────────

    private string _selectedReport = "";
    public string SelectedReport
    {
        get => _selectedReport;
        set
        {
            SetProperty(ref _selectedReport, value);
            OnPropertyChanged(nameof(IsStudentsSelected));
            OnPropertyChanged(nameof(IsFeeCollSelected));
            OnPropertyChanged(nameof(IsPendingSelected));
            OnPropertyChanged(nameof(IsRoomsSelected));
            OnPropertyChanged(nameof(IsAllotmentsSelected));
            OnPropertyChanged(nameof(IsTypeSelected));
            OnPropertyChanged(nameof(ShowSessionFilter));
            OnPropertyChanged(nameof(ShowClassFilter));
            OnPropertyChanged(nameof(ShowSectionFilter));
            OnPropertyChanged(nameof(ShowMonthFilter));
            OnPropertyChanged(nameof(ShowDateRangeFilter));
            OnPropertyChanged(nameof(ShowFloorFilter));
            // Reset section options when report type changes
            if (!ShowClassFilter)  { SelectedClassIndex   = 0; }
            if (!ShowSectionFilter){ SelectedSectionIndex = 0; }
        }
    }

    public bool IsStudentsSelected   => SelectedReport == RptStudents;
    public bool IsFeeCollSelected    => SelectedReport == RptFeeCollection;
    public bool IsPendingSelected    => SelectedReport == RptPending;
    public bool IsRoomsSelected      => SelectedReport == RptRooms;
    public bool IsAllotmentsSelected => SelectedReport == RptAllotments;

    public bool IsTypeSelected    => !string.IsNullOrEmpty(SelectedReport);
    public bool ShowSessionFilter => SelectedReport != RptRooms && SelectedReport != RptFeeCollection;
    public bool ShowClassFilter   => SelectedReport is RptStudents or RptPending or RptAllotments;
    public bool ShowSectionFilter => SelectedReport is RptStudents or RptPending;
    public bool ShowMonthFilter     => SelectedReport == RptPending;
    public bool ShowDateRangeFilter => SelectedReport == RptFeeCollection;
    public bool ShowFloorFilter   => SelectedReport is RptRooms or RptAllotments;

    // ── Filter lists ──────────────────────────────────────────────────────────

    private List<string> _sessionOptions = new();
    public List<string> SessionOptions { get => _sessionOptions; private set => SetProperty(ref _sessionOptions, value); }

    private List<string> _classOptions = new();
    public List<string> ClassOptions { get => _classOptions; private set => SetProperty(ref _classOptions, value); }

    private List<string> _sectionOptions = new();
    public List<string> SectionOptions { get => _sectionOptions; private set => SetProperty(ref _sectionOptions, value); }

    private List<string> _monthOptions = new();
    public List<string> MonthOptions { get => _monthOptions; private set => SetProperty(ref _monthOptions, value); }

    private List<string> _floorOptions = new();
    public List<string> FloorOptions { get => _floorOptions; private set => SetProperty(ref _floorOptions, value); }

    // ── Filter selection ──────────────────────────────────────────────────────

    private int _selectedSessionIndex;
    public int SelectedSessionIndex
    {
        get => _selectedSessionIndex;
        set { SetProperty(ref _selectedSessionIndex, value); ReloadClassesForSession(); ReloadMonths(); }
    }

    private int _selectedClassIndex;
    public int SelectedClassIndex
    {
        get => _selectedClassIndex;
        set { SetProperty(ref _selectedClassIndex, value); ReloadSectionsForClass(); }
    }

    private int _selectedSectionIndex;
    public int SelectedSectionIndex
    { get => _selectedSectionIndex; set => SetProperty(ref _selectedSectionIndex, value); }

    private int _selectedMonthIndex;
    public int SelectedMonthIndex
    { get => _selectedMonthIndex; set => SetProperty(ref _selectedMonthIndex, value); }

    private int _selectedFloorIndex;
    public int SelectedFloorIndex
    { get => _selectedFloorIndex; set => SetProperty(ref _selectedFloorIndex, value); }

    // ── State ─────────────────────────────────────────────────────────────────

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            SetProperty(ref _isRunning, value);
            ((Command)GenerateCommand).ChangeCanExecute();
            ((Command)ShareCommand).ChangeCanExecute();
        }
    }

    private bool _hasResults;
    public bool HasResults
    {
        get => _hasResults;
        set { SetProperty(ref _hasResults, value); ((Command)ShareCommand).ChangeCanExecute(); }
    }

    private bool _wasRun;
    public bool WasRun { get => _wasRun; set => SetProperty(ref _wasRun, value); }

    private bool _isNoResults;
    public bool IsNoResults { get => _isNoResults; set => SetProperty(ref _isNoResults, value); }

    private string _reportSummary = "";
    public string ReportSummary { get => _reportSummary; set => SetProperty(ref _reportSummary, value); }

    // ── Results visibility ────────────────────────────────────────────────────

    public bool ShowStudentResults    => WasRun && SelectedReport == RptStudents    && HasResults;
    public bool ShowFeeCollResults    => WasRun && SelectedReport == RptFeeCollection && HasResults;
    public bool ShowPendingResults    => WasRun && SelectedReport == RptPending     && HasResults;
    public bool ShowRoomResults       => WasRun && SelectedReport == RptRooms       && HasResults;
    public bool ShowAllotmentResults  => WasRun && SelectedReport == RptAllotments  && HasResults;

    private void NotifyResultVisibility()
    {
        OnPropertyChanged(nameof(ShowStudentResults));
        OnPropertyChanged(nameof(ShowFeeCollResults));
        OnPropertyChanged(nameof(ShowPendingResults));
        OnPropertyChanged(nameof(ShowRoomResults));
        OnPropertyChanged(nameof(ShowAllotmentResults));
    }

    // ── Results collections ───────────────────────────────────────────────────

    public ObservableCollection<StudentReportRow>  StudentRows   { get; }
    public ObservableCollection<FeeCollectionRow>  FeeCollRows   { get; }
    public ObservableCollection<PendingFeeRow>     PendingRows   { get; }
    public ObservableCollection<RoomOccupancyRow>  RoomRows      { get; }
    public ObservableCollection<AllotmentRow>      AllotmentRows { get; }

    // ── Load ──────────────────────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        _school   = await _db.GetSchoolAsync();
        _sessions = await _db.GetAcademicYearsAsync();

        SessionOptions = _sessions.Select(s => s.Name).Prepend("All Sessions").ToList();

        // Pre-select current session
        var current = _sessions.FirstOrDefault(s => s.IsCurrent);
        _selectedSessionIndex = current is not null
            ? _sessions.IndexOf(current) + 1
            : 0;
        OnPropertyChanged(nameof(SelectedSessionIndex));

        // Floors
        _floorNums  = await _db.GetAvailableFloorsAsync();
        FloorOptions = _floorNums.Select(f => $"Floor {f}").Prepend("All Floors").ToList();

        ReloadClassesForSession();
        ReloadMonths();
    }

    // ── Cascading filter reload ───────────────────────────────────────────────

    private async void ReloadClassesForSession()
    {
        var session = GetSelectedSession();
        if (session is null)
        {
            _allGrades   = new();
            ClassOptions = new List<string> { "All Classes" };
        }
        else
        {
            _allGrades   = await _db.GetClassGradesAsync(session.Id);
            ClassOptions = _allGrades.Select(g => g.Name).Prepend("All Classes").ToList();
        }

        _selectedClassIndex = 0;
        OnPropertyChanged(nameof(SelectedClassIndex));
        ReloadSectionsForClass();
    }

    private async void ReloadSectionsForClass()
    {
        var grade = GetSelectedGrade();
        if (grade is null)
        {
            SectionOptions = new List<string> { "All Sections" };
        }
        else
        {
            var sects = await _db.GetSectionsAsync(grade.Id);
            _allSections  = sects;
            SectionOptions = sects.Select(s => s.Name).Prepend("All Sections").ToList();
        }

        _selectedSectionIndex = 0;
        OnPropertyChanged(nameof(SelectedSectionIndex));
    }

    private void ReloadMonths()
    {
        var session = GetSelectedSession();
        var opts    = new List<string> { "All Months" };
        if (session is not null)
        {
            var d = new DateTime(session.StartDate.Year, session.StartDate.Month, 1);
            while (d <= session.EndDate && d <= DateTime.Now)
            {
                opts.Add(d.ToString("MMM yyyy"));
                d = d.AddMonths(1);
            }
        }
        MonthOptions      = opts;
        _selectedMonthIndex = 0;
        OnPropertyChanged(nameof(SelectedMonthIndex));
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private AcademicYear? GetSelectedSession()
    {
        if (_selectedSessionIndex <= 0 || _selectedSessionIndex > _sessions.Count) return null;
        return _sessions[_selectedSessionIndex - 1];
    }

    private ClassGrade? GetSelectedGrade()
    {
        if (_selectedClassIndex <= 0 || _selectedClassIndex > _allGrades.Count) return null;
        return _allGrades[_selectedClassIndex - 1];
    }

    private Section? GetSelectedSection()
    {
        if (_selectedSectionIndex <= 0 || _selectedSectionIndex > _allSections.Count) return null;
        return _allSections[_selectedSectionIndex - 1];
    }

    private (int? month, int? year) GetSelectedMonth()
    {
        if (_selectedMonthIndex <= 0 || MonthOptions.Count <= _selectedMonthIndex) return (null, null);
        if (DateTime.TryParseExact(MonthOptions[_selectedMonthIndex], "MMM yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var d))
            return (d.Month, d.Year);
        return (null, null);
    }

    private int? GetSelectedFloor()
    {
        if (_selectedFloorIndex <= 0 || _selectedFloorIndex > _floorNums.Count) return null;
        return _floorNums[_selectedFloorIndex - 1];
    }

    private static string FormatMoney(decimal v) => v > 0 ? $"₹{v:N0}" : "₹0";

    private static int MonthsElapsed(AcademicYear session, DateTime? admissionDate = null, DateTime? cutoff = null)
    {
        var sessionStart = session.StartDate;
        var start = admissionDate.HasValue && admissionDate.Value > sessionStart
            ? admissionDate.Value
            : sessionStart;
        var end = cutoff ?? DateTime.Now;
        end = end < session.EndDate ? end : session.EndDate;
        return Math.Max(1, (end.Year - start.Year) * 12 + (end.Month - start.Month) + 1);
    }

    // ── Generate dispatcher ───────────────────────────────────────────────────

    private async Task GenerateAsync()
    {
        IsRunning = true;
        WasRun    = false;
        HasResults = false;
        IsNoResults = false;

        try
        {
            switch (SelectedReport)
            {
                case RptStudents:      await GenerateStudentListAsync();    break;
                case RptFeeCollection: await GenerateFeeCollectionAsync();  break;
                case RptPending:       await GeneratePendingFeesAsync();    break;
                case RptRooms:         await GenerateRoomOccupancyAsync();  break;
                case RptAllotments:    await GenerateAllotmentsAsync();     break;
            }
        }
        finally
        {
            WasRun    = true;
            IsRunning = false;
            NotifyResultVisibility();
            IsNoResults = !HasResults;
        }
    }

    // ── 1. Student List ───────────────────────────────────────────────────────

    private async Task GenerateStudentListAsync()
    {
        var session = GetSelectedSession();
        var grade   = GetSelectedGrade();
        var section = GetSelectedSection();

        var students = await _db.GetStudentsAsync(
            academicYearId:   session?.Id,
            isActive:         true);

        if (grade   is not null) students = students.Where(s => s.ClassGradeId  == grade.Id).ToList();
        if (section is not null) students = students.Where(s => s.SectionId     == section.Id).ToList();

        // Build grade + section lookup for display
        Dictionary<int, string> gradeNames = new();
        if (session is not null)
        {
            var grades = await _db.GetClassGradesAsync(session.Id);
            gradeNames = grades.ToDictionary(g => g.Id, g => g.Name);
        }
        var allSections = await (session is not null
            ? _db.GetAllSectionsForYearAsync(session.Id)
            : Task.FromResult(new List<Section>()));
        var sectionNames = allSections.ToDictionary(s => s.Id, s => s.Name);

        StudentRows.Clear();
        int i = 1;
        foreach (var s in students.OrderBy(s => s.FirstName))
        {
            var cls  = gradeNames.TryGetValue(s.ClassGradeId, out var cn) ? cn : "";
            var sec  = s.SectionId.HasValue && sectionNames.TryGetValue(s.SectionId.Value, out var sn) ? sn : "";
            StudentRows.Add(new StudentReportRow
            {
                No            = i++,
                AdmissionNo   = s.AdmissionNumber,
                Name          = $"{s.FirstName} {s.LastName}".Trim(),
                Gender        = s.Gender ?? "",
                ClassSection  = sec.Length > 0 ? $"{cls}-{sec}" : cls,
                HostelStatus  = s.IsHostelResident ? "Hosteller" : "Day Scholar",
                IsHosteller   = s.IsHostelResident,
                Phone         = s.Phone ?? "",
                FatherName    = s.FatherName ?? "",
                FatherPhone   = s.FatherPhone ?? "",
                AdmissionDate = s.AdmissionDate.ToString("dd MMM yyyy"),
            });
        }

        int hostellers  = StudentRows.Count(r => r.IsHosteller);
        int dayScholars = StudentRows.Count(r => !r.IsHosteller);
        ReportSummary = $"{StudentRows.Count} students  •  {hostellers} hostellers  •  {dayScholars} day scholars";
        HasResults    = StudentRows.Count > 0;
    }

    // ── 2. Fee Collection ─────────────────────────────────────────────────────

    private async Task GenerateFeeCollectionAsync()
    {
        // Load all paid transactions (no session restriction for fee collection)
        var txns = await _db.GetFeeTransactionsAsync();
        txns = txns.Where(t => t.PaidDate.HasValue && t.PaidAmount > 0).ToList();

        // Filter by PaidDate using the active date range
        txns = txns
            .Where(t => t.PaidDate!.Value.Date >= FromDate.Date &&
                        t.PaidDate!.Value.Date <= ToDate.Date)
            .ToList();

        var cats     = (await _db.GetFeeCategoriesAsync(false)).ToDictionary(c => c.Id);
        var students = (await _db.GetStudentsAsync()).ToDictionary(s => s.Id);
        var year     = await _db.GetCurrentAcademicYearAsync();
        var grades   = year is not null
            ? (await _db.GetClassGradesAsync(year.Id)).ToDictionary(g => g.Id, g => g.Name)
            : new Dictionary<int, string>();

        FeeCollRows.Clear();
        int i = 1;
        foreach (var t in txns.OrderByDescending(t => t.PaidDate))
        {
            students.TryGetValue(t.StudentId, out var stu);
            cats.TryGetValue(t.FeeCategoryId, out var cat);
            FeeCollRows.Add(new FeeCollectionRow
            {
                No          = i++,
                ReceiptNo   = t.ReceiptNumber ?? "—",
                Date        = t.PaidDate!.Value.ToString("dd MMM yyyy"),
                StudentName = stu is not null ? $"{stu.FirstName} {stu.LastName}".Trim() : "—",
                ClassInfo   = stu is not null && grades.TryGetValue(stu.ClassGradeId, out var cname) ? cname : "",
                Category    = cat?.Name ?? "—",
                Amount      = FormatMoney(t.PaidAmount),
                Mode        = t.PaymentMode ?? "—",
            });
        }

        var total = txns.Sum(t => t.PaidAmount);
        ReportSummary = $"{FeeCollRows.Count} transactions  •  Total: {FormatMoney(total)}";
        HasResults    = FeeCollRows.Count > 0;
    }

    // ── 3. Pending Fees ───────────────────────────────────────────────────────

    private async Task GeneratePendingFeesAsync()
    {
        var session = GetSelectedSession();
        if (session is null) { ReportSummary = "Select a session to view pending fees."; return; }

        var grade   = GetSelectedGrade();
        var section = GetSelectedSection();

        var students   = await _db.GetStudentsAsync(academicYearId: session.Id, isActive: true);
        if (grade   is not null) students = students.Where(s => s.ClassGradeId == grade.Id).ToList();
        if (section is not null) students = students.Where(s => s.SectionId    == section.Id).ToList();

        var structures  = await _db.GetFeeStructuresAsync(session.Id);
        var categories  = (await _db.GetFeeCategoriesAsync(false)).ToDictionary(c => c.Id);
        var transactions= await _db.GetFeeTransactionsAsync(academicYearId: session.Id);
        var gradeNames  = (await _db.GetClassGradesAsync(session.Id)).ToDictionary(g => g.Id, g => g.Name);
        var sectionNames= (await _db.GetAllSectionsForYearAsync(session.Id)).ToDictionary(s => s.Id, s => s.Name);

        // Resolve month cutoff: when a specific month is selected, calculate dues
        // up to the end of that month; otherwise use today.
        var (filterMonth, filterYear) = GetSelectedMonth();
        DateTime? cutoffDate = (filterMonth.HasValue && filterYear.HasValue)
            ? new DateTime(filterYear.Value, filterMonth.Value,
                           DateTime.DaysInMonth(filterYear.Value, filterMonth.Value))
            : null;

        PendingRows.Clear();
        int i = 1;
        foreach (var stu in students.OrderBy(s => s.FirstName))
        {
            var stuTxns = transactions.Where(t => t.StudentId == stu.Id).ToList();
            int months = MonthsElapsed(session, stu.AdmissionDate, cutoffDate);
            decimal tuitionPending = 0, hostelPending = 0, miscPending = 0;

            foreach (var cat in categories.Values.Where(c => c.IsActive).OrderBy(c => c.DisplayOrder))
            {
                if (cat.IsHostelFee && !stu.IsHostelResident) continue;

                decimal totalDue;

                if (cat.IsMonthly)
                {
                    var rate = cat.IsHostelFee ? stu.MonthlyHostelFee : stu.MonthlyTuitionFee;
                    if (rate <= 0) continue;
                    totalDue = rate * months;
                }
                else
                {
                    // One-time fee: use fee structure
                    var str = structures.Where(s => s.IsActive && s.FeeCategoryId == cat.Id)
                                        .FirstOrDefault(s => s.ClassGradeId == stu.ClassGradeId || s.ClassGradeId == null);
                    if (str == null) continue;
                    totalDue = str.Amount;
                }

                decimal totalPaid = stuTxns.Where(t => t.FeeCategoryId == cat.Id).Sum(t => t.PaidAmount);
                decimal pending   = Math.Max(0, totalDue - totalPaid);

                if (cat.IsHostelFee)     hostelPending  += pending;
                else if (!cat.IsMonthly) miscPending    += pending;
                else                     tuitionPending += pending;
            }

            var total = tuitionPending + hostelPending + miscPending;
            if (total <= 0) continue;

            var cls = gradeNames.TryGetValue(stu.ClassGradeId, out var cn) ? cn : "";
            var sec = stu.SectionId.HasValue && sectionNames.TryGetValue(stu.SectionId.Value, out var sn) ? sn : "";

            PendingRows.Add(new PendingFeeRow
            {
                No           = i++,
                AdmissionNo  = stu.AdmissionNumber,
                Name         = $"{stu.FirstName} {stu.LastName}".Trim(),
                ClassSection = sec.Length > 0 ? $"{cls}-{sec}" : cls,
                HostelStatus = stu.IsHostelResident ? "Hosteller" : "Day Scholar",
                TuitionDue   = FormatMoney(tuitionPending),
                HostelDue    = FormatMoney(hostelPending),
                MiscDue      = FormatMoney(miscPending),
                TotalDue     = FormatMoney(total),
                TotalAmount  = total,
            });
        }

        var grandTotal = PendingRows.Sum(r => r.TotalAmount);
        ReportSummary  = $"{PendingRows.Count} defaulters  •  Total pending: {FormatMoney(grandTotal)}";
        HasResults     = PendingRows.Count > 0;
    }

    // ── 4. Room Occupancy ─────────────────────────────────────────────────────

    private async Task GenerateRoomOccupancyAsync()
    {
        var floor = GetSelectedFloor();

        var rooms      = await _db.GetAllRoomsAsync();
        if (floor.HasValue) rooms = rooms.Where(r => r.Floor == floor.Value).ToList();

        var allotments = await _db.GetHostelAllotmentsAsync(activeOnly: true);
        var students   = (await _db.GetStudentsAsync()).ToDictionary(s => s.Id, s => $"{s.FirstName} {s.LastName}".Trim());

        RoomRows.Clear();
        int i = 1;
        foreach (var room in rooms.OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber))
        {
            var roomAllots = allotments.Where(a => a.RoomId == room.Id).ToList();
            var names      = roomAllots
                .Select(a => students.TryGetValue(a.StudentId, out var n) ? n.Split(' ')[0] : "?")
                .ToList();

            RoomRows.Add(new RoomOccupancyRow
            {
                No               = i++,
                RoomNo           = room.RoomNumber,
                FloorDisplay     = $"Floor {room.Floor}",
                RoomType         = room.RoomType,
                Capacity         = room.Capacity,
                Occupied         = roomAllots.Count,
                Vacant           = Math.Max(0, room.Capacity - roomAllots.Count),
                OccupancyDisplay = $"{roomAllots.Count}/{room.Capacity}",
                OccupantNames    = names.Count > 0 ? string.Join(", ", names) : "Vacant",
                HasOccupants     = names.Count > 0,
                IsFull           = roomAllots.Count >= room.Capacity,
            });
        }

        int totalCap  = RoomRows.Sum(r => r.Capacity);
        int totalOcc  = RoomRows.Sum(r => r.Occupied);
        int totalVac  = RoomRows.Sum(r => r.Vacant);
        string pct    = totalCap > 0 ? $"{totalOcc * 100 / totalCap}%" : "0%";
        ReportSummary = $"{RoomRows.Count} rooms  •  {totalOcc}/{totalCap} occupied ({pct})  •  {totalVac} vacant";
        HasResults    = RoomRows.Count > 0;
    }

    // ── 5. Hostel Allotments ──────────────────────────────────────────────────

    private async Task GenerateAllotmentsAsync()
    {
        var session = GetSelectedSession();
        var floor   = GetSelectedFloor();

        var allotments = await _db.GetHostelAllotmentsAsync(
            academicYearId: session?.Id, activeOnly: true);

        var rooms    = (await _db.GetAllRoomsAsync()).ToDictionary(r => r.Id);
        var students = (await _db.GetStudentsAsync()).ToDictionary(s => s.Id);
        var grades   = session is not null
            ? (await _db.GetClassGradesAsync(session.Id)).ToDictionary(g => g.Id, g => g.Name)
            : new Dictionary<int, string>();
        var sectionNames = session is not null
            ? (await _db.GetAllSectionsForYearAsync(session.Id)).ToDictionary(s => s.Id, s => s.Name)
            : new Dictionary<int, string>();

        if (floor.HasValue)
            allotments = allotments
                .Where(a => rooms.TryGetValue(a.RoomId, out var r) && r.Floor == floor.Value)
                .ToList();

        AllotmentRows.Clear();
        int i = 1;
        foreach (var a in allotments.OrderBy(a =>
            rooms.TryGetValue(a.RoomId, out var r) ? r.RoomNumber : ""))
        {
            rooms.TryGetValue(a.RoomId, out var room);
            students.TryGetValue(a.StudentId, out var stu);
            var cls = stu is not null && grades.TryGetValue(stu.ClassGradeId, out var cn) ? cn : "";
            var sec = stu?.SectionId.HasValue == true &&
                      sectionNames.TryGetValue(stu.SectionId!.Value, out var sn) ? sn : "";

            AllotmentRows.Add(new AllotmentRow
            {
                No            = i++,
                RoomNo        = room?.RoomNumber ?? "—",
                FloorDisplay  = room is not null ? $"Floor {room.Floor}" : "—",
                BedNo         = a.BedNumber ?? "—",
                StudentName   = stu is not null ? $"{stu.FirstName} {stu.LastName}".Trim() : "—",
                AdmissionNo   = stu?.AdmissionNumber ?? "—",
                ClassSection  = sec.Length > 0 ? $"{cls}-{sec}" : cls,
                AllotmentDate = a.AllotmentDate.ToString("dd MMM yyyy"),
            });
        }

        ReportSummary = $"{AllotmentRows.Count} allotments";
        HasResults    = AllotmentRows.Count > 0;
    }

    // ── Share ─────────────────────────────────────────────────────────────────

    private async Task ShareAsync()
    {
        try
        {
            var text      = BuildShareText();
            var title     = SelectedReport switch
            {
                RptStudents      => "Student_List",
                RptFeeCollection => "Fee_Collection",
                RptPending       => "Pending_Fees",
                RptRooms         => "Room_Occupancy",
                RptAllotments    => "Hostel_Allotments",
                _                => "Report"
            };
            var fileName  = $"{title}_{DateTime.Now:yyyyMMdd_HHmm}.txt";
            var filePath  = Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllTextAsync(filePath, text);
            await Share.RequestAsync(new ShareFileRequest
            {
                Title = $"Share {title.Replace('_', ' ')} Report",
                File  = new ShareFile(filePath, "text/plain")
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Share Failed", ex.Message, "OK");
        }
    }

    private string BuildShareText()
    {
        var sb    = new System.Text.StringBuilder();
        var school= _school?.Name ?? "AV Hostel";
        var now   = DateTime.Now.ToString("dd MMM yyyy, hh:mm tt");

        void Header(string title, string filter)
        {
            sb.AppendLine(school);
            sb.AppendLine(title);
            if (!string.IsNullOrEmpty(filter)) sb.AppendLine(filter);
            sb.AppendLine($"Generated: {now}");
            sb.AppendLine(ReportSummary);
            sb.AppendLine(new string('─', 48));
        }

        switch (SelectedReport)
        {
            case RptStudents:
                Header("STUDENT LIST REPORT",
                    $"Session: {SessionOptions.ElementAtOrDefault(SelectedSessionIndex) ?? "All"}  |  " +
                    $"Class: {ClassOptions.ElementAtOrDefault(SelectedClassIndex) ?? "All"}");
                foreach (var r in StudentRows)
                {
                    sb.AppendLine($"{r.No}. {r.AdmissionNo}  {r.Name}");
                    sb.AppendLine($"   {r.ClassSection}  |  {r.HostelStatus}  |  {r.Gender}");
                    if (!string.IsNullOrEmpty(r.Phone))
                        sb.AppendLine($"   Ph: {r.Phone}  Father: {r.FatherName}  {r.FatherPhone}");
                    sb.AppendLine($"   Admitted: {r.AdmissionDate}");
                    sb.AppendLine();
                }
                break;

            case RptFeeCollection:
                Header("FEE COLLECTION REPORT",
                    $"Session: {SessionOptions.ElementAtOrDefault(SelectedSessionIndex) ?? "All"}  |  " +
                    $"Period: {SelectedDateRange}");
                foreach (var r in FeeCollRows)
                {
                    sb.AppendLine($"{r.No}. {r.ReceiptNo}  {r.Date}");
                    sb.AppendLine($"   {r.StudentName}  ({r.ClassInfo})");
                    sb.AppendLine($"   {r.Category}  |  {r.Amount}  |  {r.Mode}");
                    sb.AppendLine();
                }
                break;

            case RptPending:
                Header("PENDING FEES / DEFAULTERS",
                    $"Session: {SessionOptions.ElementAtOrDefault(SelectedSessionIndex) ?? "All"}  |  " +
                    $"Class: {ClassOptions.ElementAtOrDefault(SelectedClassIndex) ?? "All"}");
                foreach (var r in PendingRows)
                {
                    sb.AppendLine($"{r.No}. {r.AdmissionNo}  {r.Name}");
                    sb.AppendLine($"   {r.ClassSection}  |  {r.HostelStatus}");
                    sb.AppendLine($"   Tuition: {r.TuitionDue}  Hostel: {r.HostelDue}  Misc: {r.MiscDue}");
                    sb.AppendLine($"   TOTAL PENDING: {r.TotalDue}");
                    sb.AppendLine();
                }
                break;

            case RptRooms:
                Header("ROOM OCCUPANCY REPORT",
                    $"Floor: {FloorOptions.ElementAtOrDefault(SelectedFloorIndex) ?? "All"}");
                foreach (var r in RoomRows)
                {
                    sb.AppendLine($"{r.No}. Room {r.RoomNo}  ({r.FloorDisplay})  {r.RoomType}");
                    sb.AppendLine($"   {r.OccupancyDisplay} occupied  |  {r.Vacant} vacant");
                    if (r.HasOccupants) sb.AppendLine($"   Occupants: {r.OccupantNames}");
                    sb.AppendLine();
                }
                break;

            case RptAllotments:
                Header("HOSTEL ALLOTMENT LIST",
                    $"Session: {SessionOptions.ElementAtOrDefault(SelectedSessionIndex) ?? "All"}  |  " +
                    $"Floor: {FloorOptions.ElementAtOrDefault(SelectedFloorIndex) ?? "All"}");
                foreach (var r in AllotmentRows)
                {
                    sb.AppendLine($"{r.No}. Room {r.RoomNo}  {r.FloorDisplay}  Bed: {r.BedNo}");
                    sb.AppendLine($"   {r.StudentName}  ({r.AdmissionNo})");
                    sb.AppendLine($"   {r.ClassSection}  |  Allotted: {r.AllotmentDate}");
                    sb.AppendLine();
                }
                break;
        }

        return sb.ToString();
    }
}
