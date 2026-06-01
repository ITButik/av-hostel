using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Fees;

// ── DTOs ─────────────────────────────────────────────────────────────────────

public class StudentFeeItem
{
    public int     Id                { get; set; }
    public string  FullName          { get; set; } = string.Empty;
    public string  AdmissionNumber   { get; set; } = string.Empty;
    public string  ClassInfo         { get; set; } = string.Empty;
    public string  Initials          { get; set; } = string.Empty;
    public string  AvatarColor       { get; set; } = "#2563EB";
    public bool    IsHostelResident  { get; set; }
    public int     AcademicYearId    { get; set; }
    public int     ClassGradeId      { get; set; }
    public decimal  MonthlyTuitionFee { get; set; }
    public decimal  MonthlyHostelFee  { get; set; }
    public DateTime AdmissionDate     { get; set; }
}

// Informational pending row (read-only, not selectable)
public class PendingFeeItem : ObservableObject
{
    public int     CategoryId    { get; set; }
    public string  CategoryName  { get; set; } = string.Empty;
    public bool    IsMonthly     { get; set; }
    public bool    IsHostelFee   { get; set; }
    public decimal TotalDue      { get; set; }
    public decimal TotalPaid     { get; set; }
    public decimal Pending       { get; set; }
    public bool    HasPending    => Pending > 0;
    public string  PendingDisplay => $"₹{Pending:N0}";
    public string  TotalDueDisplay => $"₹{TotalDue:N0}";
    public string  TotalPaidDisplay => $"₹{TotalPaid:N0}";
}

// A selectable month chip
public class MonthChipItem : ObservableObject
{
    public string  Name      { get; set; } = "";   // "Apr 2025" or "One-time"
    public string  ShortName { get; set; } = "";   // "Apr" or "One-time"
    public bool    IsNa      { get; set; }
    public ICommand? ToggleCommand { get; set; }

    private bool _isSelected;
    public bool IsSelected { get => _isSelected; set => SetProperty(ref _isSelected, value); }
}

// A single fee entry row the user fills in
public class FeeLineItem : ObservableObject
{
    public static string CustomOption => "Custom / Other";

    // Set once when created
    public List<string>           FeeTypeOptions { get; set; } = new();
    public Dictionary<string,int> CategoryIdMap  { get; set; } = new();
    public Dictionary<string,decimal> PendingMap { get; set; } = new();

    // Month chips (multiselect)
    public List<MonthChipItem> MonthChips { get; set; } = new();

    public void OnMonthSelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedMonthsDisplay));
        OnPropertyChanged(nameof(SelectedChips));
    }

    public List<MonthChipItem> SelectedChips =>
        MonthChips.Where(c => c.IsSelected).ToList();

    public string SelectedMonthsDisplay
    {
        get
        {
            var sel = MonthChips.Where(c => c.IsSelected && !c.IsNa).ToList();
            if (!sel.Any() && MonthChips.Any(c => c.IsNa && c.IsSelected)) return "One-time";
            return sel.Count switch
            {
                0 => "Select month(s)",
                1 => sel[0].Name,
                _ => $"{sel.Count} months selected"
            };
        }
    }

    private string? _selectedFeeType;
    public string? SelectedFeeType
    {
        get => _selectedFeeType;
        set
        {
            SetProperty(ref _selectedFeeType, value);
            IsCustomType = value == CustomOption;
            OnPropertyChanged(nameof(IsCustomType));
            OnPropertyChanged(nameof(PendingHint));
            OnPropertyChanged(nameof(HasPendingHint));
            // Auto-fill amount with pending if available and amount is still 0
            if (!IsCustomType && value != null &&
                PendingMap.TryGetValue(value, out var p) && p > 0 &&
                (string.IsNullOrWhiteSpace(AmountText) || AmountText == "0"))
                AmountText = ((int)p).ToString();
        }
    }

    private bool _isCustomType;
    public bool IsCustomType { get => _isCustomType; set => SetProperty(ref _isCustomType, value); }

    private string _customFeeName = "";
    public string CustomFeeName
    { get => _customFeeName; set => SetProperty(ref _customFeeName, value); }

    private string _amountText = "";
    public string AmountText
    { get => _amountText; set => SetProperty(ref _amountText, value); }

    // Derived
    public decimal Amount     => decimal.TryParse(AmountText, out var a) ? a : 0;
    public int     CategoryId => CategoryIdMap.TryGetValue(SelectedFeeType ?? "", out var id) ? id : 0;
    public string  EffectiveCategoryName => IsCustomType ? CustomFeeName.Trim() : (SelectedFeeType ?? "");

    public decimal PendingForType => !IsCustomType && SelectedFeeType != null &&
                                     PendingMap.TryGetValue(SelectedFeeType, out var p) ? p : 0;
    public string  PendingHint    => PendingForType > 0 ? $"₹{PendingForType:N0} pending" : "";
    public bool    HasPendingHint => PendingForType > 0;
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public class FeeCollectionViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private AcademicYear? _currentYear;
    private List<FeeCategory> _categories = new();
    private List<string> _monthOptions   = new();
    private List<string> _feeTypeOptions = new();
    private Dictionary<string,int>     _categoryIdMap  = new();
    private Dictionary<string,decimal> _pendingMap     = new();

    // ── Step 1 filter backing data ────────────────────────────────────────────
    private List<StudentFeeItem>  _allStudents     = new();
    private List<ClassGrade>      _filterGrades    = new();
    private List<int>             _filterFloorNums = new();
    private List<Room>            _filterRooms     = new();
    private Dictionary<int, Room> _studentRoomMap  = new();

    public FeeCollectionViewModel(DatabaseService db)
    {
        _db = db;
        SearchResults = new ObservableCollection<StudentFeeItem>();
        PendingItems  = new ObservableCollection<PendingFeeItem>();
        FeeLineItems  = new ObservableCollection<FeeLineItem>();

        SelectStudentCommand= new Command<StudentFeeItem>(async item => await SelectStudentAsync(item));
        BackCommand         = new Command(() =>
        {
            if (CurrentStep > 1) { CurrentStep = 1; SelectedStudent = null; }
            else Shell.Current.GoToAsync("..");
        });
        AddFeeLineCommand    = new Command(AddFeeLine);
        RemoveFeeLineCommand = new Command<FeeLineItem>(RemoveFeeLine);
        CollectCommand       = new Command(async () => await CollectAsync(), () => !IsBusy);
    }

    public void PresetStudentId(int id) => _presetStudentId = id;
    private int _presetStudentId;

    // ── Commands ──────────────────────────────────────────────────────────────
    public ICommand SelectStudentCommand { get; }
    public ICommand BackCommand          { get; }
    public ICommand AddFeeLineCommand    { get; }
    public ICommand RemoveFeeLineCommand { get; }
    public ICommand CollectCommand       { get; }

    // ── Step management ───────────────────────────────────────────────────────
    private int _currentStep = 1;
    public int CurrentStep
    {
        get => _currentStep;
        set { SetProperty(ref _currentStep, value); OnPropertyChanged(nameof(IsStep1)); OnPropertyChanged(nameof(IsStep2)); }
    }
    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;

    // ── Step 1: search + filters ──────────────────────────────────────────────
    private string _searchText = string.Empty;
    public string SearchText
    { get => _searchText; set { SetProperty(ref _searchText, value); ApplyFilters(); } }

    private List<string> _classFilterOptions = new();
    public List<string> ClassFilterOptions
    { get => _classFilterOptions; private set => SetProperty(ref _classFilterOptions, value); }

    private List<string> _floorFilterOptions = new();
    public List<string> FloorFilterOptions
    { get => _floorFilterOptions; private set => SetProperty(ref _floorFilterOptions, value); }

    private List<string> _roomFilterOptions = new();
    public List<string> RoomFilterOptions
    { get => _roomFilterOptions; private set => SetProperty(ref _roomFilterOptions, value); }

    private int _selectedClassIdx;
    public int SelectedClassIdx
    { get => _selectedClassIdx; set { SetProperty(ref _selectedClassIdx, value); ApplyFilters(); } }

    private int _selectedFloorIdx;
    public int SelectedFloorIdx
    { get => _selectedFloorIdx; set { SetProperty(ref _selectedFloorIdx, value); ReloadRoomFilter(); ApplyFilters(); } }

    private int _selectedRoomIdx;
    public int SelectedRoomIdx
    { get => _selectedRoomIdx; set { SetProperty(ref _selectedRoomIdx, value); ApplyFilters(); } }

    private int _totalCount;
    public int TotalCount { get => _totalCount; set => SetProperty(ref _totalCount, value); }

    public ObservableCollection<StudentFeeItem> SearchResults { get; }

    // ── Step 2: student header ────────────────────────────────────────────────
    private StudentFeeItem? _selectedStudent;
    public StudentFeeItem? SelectedStudent
    {
        get => _selectedStudent;
        set { SetProperty(ref _selectedStudent, value); OnPropertyChanged(nameof(HasSelectedStudent)); }
    }
    public bool HasSelectedStudent => _selectedStudent != null;

    // Pending info (read-only reference strip)
    public ObservableCollection<PendingFeeItem> PendingItems { get; }
    private bool _hasPendingInfo;
    public bool HasPendingInfo { get => _hasPendingInfo; set => SetProperty(ref _hasPendingInfo, value); }

    // Fee entry rows
    public ObservableCollection<FeeLineItem> FeeLineItems { get; }

    private decimal _totalAmount;
    public decimal TotalAmount { get => _totalAmount; set { SetProperty(ref _totalAmount, value); OnPropertyChanged(nameof(TotalAmountDisplay)); } }
    public string TotalAmountDisplay => $"₹{TotalAmount:N0}";

    // ── Payment details ───────────────────────────────────────────────────────
    public List<string> PaymentModeOptions => PaymentModes.All;

    private string? _selectedMode = PaymentModes.Cash;
    public string? SelectedMode
    {
        get => _selectedMode;
        set { SetProperty(ref _selectedMode, value); OnPropertyChanged(nameof(IsReferenceRequired)); }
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

    // ── Init ──────────────────────────────────────────────────────────────────
    public async Task InitializeAsync()
    {
        _currentYear = await _db.GetCurrentAcademicYearAsync();
        _categories  = await _db.GetFeeCategoriesAsync(activeOnly: true);

        // Build fee type options: category names + Custom
        _feeTypeOptions = _categories.Select(c => c.Name).ToList();
        _feeTypeOptions.Add(FeeLineItem.CustomOption);
        _categoryIdMap  = _categories.ToDictionary(c => c.Name, c => c.Id);

        // Build month options from session
        _monthOptions = new List<string> { "One-time" };
        if (_currentYear != null)
        {
            var d = new DateTime(_currentYear.StartDate.Year, _currentYear.StartDate.Month, 1);
            while (d <= _currentYear.EndDate)
            {
                // Use InvariantCulture so month names are always English ("Sep", not "sept")
                _monthOptions.Add(d.ToString("MMM yyyy", CultureInfo.InvariantCulture));
                d = d.AddMonths(1);
            }
        }

        await LoadStudentsAsync();

        if (_presetStudentId > 0)
        {
            var found = _allStudents.FirstOrDefault(s => s.Id == _presetStudentId);
            if (found != null) await SelectStudentAsync(found);
        }
    }

    // ── Student list + filters ────────────────────────────────────────────────
    private async Task LoadStudentsAsync()
    {
        if (_currentYear == null) return;
        IsBusy = true;
        try
        {
            var grades   = (await _db.GetClassGradesAsync(_currentYear.Id)).ToDictionary(g => g.Id);
            var students = await _db.GetStudentsAsync(isActive: true);

            // Build studentId → current room mapping
            var allotments = await _db.GetHostelAllotmentsAsync(activeOnly: true);
            var rooms      = (await _db.GetAllRoomsAsync()).ToDictionary(r => r.Id);
            _studentRoomMap = allotments
                .Where(a => rooms.ContainsKey(a.RoomId))
                .GroupBy(a => a.StudentId)
                .ToDictionary(g => g.Key, g => rooms[g.First().RoomId]);

            _allStudents = students
                .Select(s => BuildStudentItem(s, grades.ToDictionary(kv => kv.Key, kv => kv.Value.Name)))
                .ToList();

            // Class filter options
            _filterGrades     = grades.Values.OrderBy(g => g.DisplayOrder).ToList();
            ClassFilterOptions = _filterGrades.Select(g => g.Name).Prepend("All Classes").ToList();

            // Floor filter options
            _filterFloorNums  = await _db.GetAvailableFloorsAsync();
            FloorFilterOptions = _filterFloorNums.Select(f => $"Floor {f}").Prepend("All Floors").ToList();
            RoomFilterOptions  = new List<string> { "All Rooms" };

            // Reset all filters to "All …" (index 0) so Pickers display their default item
            _selectedClassIdx = 0; OnPropertyChanged(nameof(SelectedClassIdx));
            _selectedFloorIdx = 0; OnPropertyChanged(nameof(SelectedFloorIdx));
            _selectedRoomIdx  = 0; OnPropertyChanged(nameof(SelectedRoomIdx));

            ApplyFilters();
        }
        finally { IsBusy = false; }
    }

    private async void ReloadRoomFilter()
    {
        if (_selectedFloorIdx <= 0 || _selectedFloorIdx > _filterFloorNums.Count)
        {
            _filterRooms      = new();
            RoomFilterOptions = new List<string> { "All Rooms" };
            _selectedRoomIdx  = 0;
            OnPropertyChanged(nameof(SelectedRoomIdx));
            return;
        }
        int floor     = _filterFloorNums[_selectedFloorIdx - 1];
        _filterRooms  = await _db.GetRoomsByFloorAsync(floor);
        RoomFilterOptions = _filterRooms.Select(r => $"Room {r.RoomNumber}").Prepend("All Rooms").ToList();
        _selectedRoomIdx  = 0;
        OnPropertyChanged(nameof(SelectedRoomIdx));
    }

    private void ApplyFilters()
    {
        var filtered = _allStudents.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(_searchText))
        {
            var q = _searchText.Trim();
            filtered = filtered.Where(s =>
                s.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                s.AdmissionNumber.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        if (_selectedClassIdx > 0 && _selectedClassIdx <= _filterGrades.Count)
        {
            var gradeId = _filterGrades[_selectedClassIdx - 1].Id;
            filtered = filtered.Where(s => s.ClassGradeId == gradeId);
        }

        if (_selectedFloorIdx > 0 && _selectedFloorIdx <= _filterFloorNums.Count)
        {
            int floor = _filterFloorNums[_selectedFloorIdx - 1];
            filtered  = filtered.Where(s =>
                _studentRoomMap.TryGetValue(s.Id, out var r) && r.Floor == floor);
        }

        if (_selectedRoomIdx > 0 && _selectedRoomIdx <= _filterRooms.Count)
        {
            int roomId = _filterRooms[_selectedRoomIdx - 1].Id;
            filtered   = filtered.Where(s =>
                _studentRoomMap.TryGetValue(s.Id, out var r) && r.Id == roomId);
        }

        var list = filtered.OrderBy(s => s.FullName).ToList();
        SearchResults.Clear();
        foreach (var s in list) SearchResults.Add(s);
        TotalCount = list.Count;
    }

    private async Task SelectStudentAsync(StudentFeeItem item)
    {
        SelectedStudent = item;
        CurrentStep     = 2;
        await LoadPendingInfoAsync(item);
        FeeLineItems.Clear();
        AddFeeLine();   // Start with one empty row
    }

    // ── Pending info (read-only) ──────────────────────────────────────────────
    private async Task LoadPendingInfoAsync(StudentFeeItem student)
    {
        if (_currentYear == null) return;

        var transactions = await _db.GetFeeTransactionsAsync(studentId: student.Id, academicYearId: _currentYear.Id);
        var structures   = await _db.GetFeeStructuresAsync(_currentYear.Id, student.ClassGradeId);

        var now = DateTime.Now < _currentYear.EndDate ? DateTime.Now : _currentYear.EndDate;
        // Count months from the student's admission date (or session start, whichever is later)
        var effectiveStart = student.AdmissionDate > _currentYear.StartDate
            ? student.AdmissionDate
            : _currentYear.StartDate;
        int months = Math.Max(1, Math.Min(
            (now.Year - effectiveStart.Year) * 12 +
            (now.Month - effectiveStart.Month) + 1, 12));

        _pendingMap = new Dictionary<string, decimal>();
        PendingItems.Clear();

        foreach (var cat in _categories)
        {
            if (cat.IsHostelFee && !student.IsHostelResident) continue;

            decimal totalDue;
            if (cat.IsMonthly)
            {
                var rate = cat.IsHostelFee ? student.MonthlyHostelFee : student.MonthlyTuitionFee;
                if (rate <= 0) continue;
                totalDue = rate * months;
            }
            else
            {
                var str = structures.FirstOrDefault(s => s.FeeCategoryId == cat.Id && s.ClassGradeId == student.ClassGradeId)
                       ?? structures.FirstOrDefault(s => s.FeeCategoryId == cat.Id && s.ClassGradeId == null);
                if (str == null) continue;
                totalDue = str.Amount;
            }

            decimal totalPaid = transactions.Where(t => t.FeeCategoryId == cat.Id).Sum(t => t.PaidAmount);
            decimal pending   = Math.Max(0, totalDue - totalPaid);
            _pendingMap[cat.Name] = pending;

            PendingItems.Add(new PendingFeeItem
            {
                CategoryId   = cat.Id,
                CategoryName = cat.Name,
                IsMonthly    = cat.IsMonthly,
                IsHostelFee  = cat.IsHostelFee,
                TotalDue     = totalDue,
                TotalPaid    = totalPaid,
                Pending      = pending
            });
        }

        HasPendingInfo = PendingItems.Any(p => p.HasPending);
    }

    // ── Fee line management ───────────────────────────────────────────────────

    private void AddFeeLine()
    {
        var item = new FeeLineItem
        {
            FeeTypeOptions = _feeTypeOptions,
            CategoryIdMap  = _categoryIdMap,
            PendingMap     = _pendingMap,
        };

        // Build month chips; capture item in closures
        var now          = DateTime.Now;
        var defaultMonth = now.ToString("MMM yyyy", CultureInfo.InvariantCulture);
        var chips = new List<MonthChipItem>();

        foreach (var opt in _monthOptions)
        {
            bool isNa = opt == "One-time";
            string shortName = isNa ? "One-time"
                : (DateTime.TryParseExact(opt, "MMM yyyy",
                       CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    ? d.ToString("MMM", CultureInfo.InvariantCulture) : opt);

            var chip = new MonthChipItem { Name = opt, ShortName = shortName, IsNa = isNa };

            // Default: select the current month
            if (!isNa && opt == defaultMonth) chip.IsSelected = true;

            var capturedChip = chip;
            capturedChip.ToggleCommand = new Command(() =>
            {
                if (capturedChip.IsNa)
                {
                    foreach (var c in item.MonthChips) c.IsSelected = false;
                    capturedChip.IsSelected = true;
                }
                else
                {
                    // Deselect N/A if it was on
                    var na = item.MonthChips.FirstOrDefault(c => c.IsNa);
                    if (na?.IsSelected == true) na.IsSelected = false;
                    capturedChip.IsSelected = !capturedChip.IsSelected;
                }
                item.OnMonthSelectionChanged();
            });
            chips.Add(chip);
        }

        // If current month not in range, select first real month
        if (!chips.Any(c => c.IsSelected) && chips.Count > 1)
            chips[1].IsSelected = true;

        item.MonthChips = chips;

        item.PropertyChanged += OnLineItemChanged;
        FeeLineItems.Add(item);
        RecalcTotal();
    }

    private void OnLineItemChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FeeLineItem.AmountText))
            RecalcTotal();
    }

    private void RemoveFeeLine(FeeLineItem item)
    {
        item.PropertyChanged -= OnLineItemChanged;
        FeeLineItems.Remove(item);
        RecalcTotal();
    }

    private void RecalcTotal()
    {
        TotalAmount = FeeLineItems.Sum(l => l.Amount);
    }

    // ── Collect ───────────────────────────────────────────────────────────────
    private async Task CollectAsync()
    {
        StatusMessage = null;

        if (SelectedStudent == null) { StatusMessage = "No student selected."; return; }
        if (!FeeLineItems.Any())     { StatusMessage = "Add at least one fee item."; return; }

        // Validate each line
        for (int i = 0; i < FeeLineItems.Count; i++)
        {
            var line = FeeLineItems[i];
            if (string.IsNullOrWhiteSpace(line.SelectedFeeType))
            { StatusMessage = $"Row {i + 1}: Select a fee type."; return; }
            if (line.IsCustomType && string.IsNullOrWhiteSpace(line.CustomFeeName))
            { StatusMessage = $"Row {i + 1}: Enter a fee description."; return; }
            if (line.Amount <= 0)
            { StatusMessage = $"Row {i + 1}: Enter a valid amount."; return; }
        }

        RecalcTotal();
        if (TotalAmount <= 0) { StatusMessage = "Total amount must be greater than zero."; return; }

        if (string.IsNullOrWhiteSpace(SelectedMode))
        { StatusMessage = "Select a payment mode."; return; }
        if (PaymentModes.RequiresReference(SelectedMode) && string.IsNullOrWhiteSpace(TransactionReference))
        { StatusMessage = $"Transaction reference is required for {SelectedMode}."; return; }

        IsBusy = true;
        int firstTxId = 0;
        try
        {
            var yearName = _currentYear?.Name ?? DateTime.Now.Year.ToString();
            var receipt  = _db.GenerateReceiptNumber(yearName);

            var miscCat = _categories.FirstOrDefault(c => !c.IsHostelFee && !c.IsMonthly);

            foreach (var line in FeeLineItems)
            {
                int catId = line.CategoryId;
                string? customNote = null;
                if (catId == 0)
                {
                    catId      = miscCat?.Id ?? (_categories.FirstOrDefault()?.Id ?? 0);
                    customNote = line.EffectiveCategoryName;
                }

                // Determine which months are selected
                var monthChips = line.MonthChips.Where(c => c.IsSelected && !c.IsNa).ToList();
                bool isOneTime  = !monthChips.Any();   // N/A or nothing selected

                if (isOneTime)
                {
                    // Single transaction with no specific month
                    await SaveTx(SelectedStudent.Id, catId, receipt, line.Amount,
                                 PaidDate.Month, PaidDate.Year, customNote);
                    continue;
                }

                // Distribute amount equally across selected months
                int    n             = monthChips.Count;
                decimal perMonth     = Math.Round(line.Amount / n, 2);
                decimal lastAmount   = line.Amount - perMonth * (n - 1);

                for (int mi = 0; mi < n; mi++)
                {
                    var mc = monthChips[mi];
                    decimal amt = (mi == n - 1) ? lastAmount : perMonth;

                    int month = PaidDate.Month, yr = PaidDate.Year;
                    if (DateTime.TryParseExact(mc.Name, "MMM yyyy",
                            CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                    { month = d.Month; yr = d.Year; }

                    await SaveTx(SelectedStudent.Id, catId, receipt, amt, month, yr, customNote);
                }
            }

            async Task SaveTx(int stuId, int catId, string rcpt, decimal amt,
                               int month, int yr, string? note)
            {
                var tx = new FeeTransaction
                {
                    StudentId            = stuId,
                    FeeCategoryId        = catId,
                    AcademicYearId       = _currentYear?.Id ?? 0,
                    ReceiptNumber        = rcpt,
                    Amount               = amt,
                    PaidAmount           = amt,
                    Status               = FeeStatus.Paid,
                    PaymentMode          = SelectedMode,
                    TransactionReference = TransactionReference?.Trim(),
                    Notes                = note ?? Notes?.Trim(),
                    DueDate              = PaidDate,
                    PaidDate             = PaidDate,
                    Month                = month,
                    Year                 = yr,
                    CollectedByUserId    = 1,
                    CreatedAt            = DateTime.Now,
                    UpdatedAt            = DateTime.Now,
                };
                await _db.SaveFeeTransactionAsync(tx);
                if (firstTxId == 0) firstTxId = tx.Id;
            }

            await Shell.Current.GoToAsync($"feereceipt?transactionId={firstTxId}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Collection failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static StudentFeeItem BuildStudentItem(Student s, Dictionary<int, string> grades)
    {
        var colors = new[] { "#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2" };
        grades.TryGetValue(s.ClassGradeId, out var cls);
        return new StudentFeeItem
        {
            Id               = s.Id,
            FullName         = $"{s.FirstName} {s.LastName}".Trim(),
            AdmissionNumber  = s.AdmissionNumber,
            ClassInfo        = cls ?? "—",
            Initials         = $"{(s.FirstName.Length > 0 ? s.FirstName[0] : ' ')}{(s.LastName.Length > 0 ? s.LastName[0] : ' ')}".Trim().ToUpperInvariant(),
            AvatarColor      = colors[Math.Abs((s.FirstName + s.LastName).GetHashCode()) % colors.Length],
            IsHostelResident  = s.IsHostelResident,
            AcademicYearId   = s.AcademicYearId,
            ClassGradeId     = s.ClassGradeId,
            MonthlyTuitionFee = s.MonthlyTuitionFee,
            MonthlyHostelFee  = s.MonthlyHostelFee,
            AdmissionDate     = s.AdmissionDate
        };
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
