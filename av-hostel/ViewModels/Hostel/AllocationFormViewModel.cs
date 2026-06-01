using System.Collections.ObjectModel;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Hostel;

// ── Room picker DTO ───────────────────────────────────────────────────────────

public class RoomPickerItem
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public int OccupiedCount { get; set; }
    public bool IsActive { get; set; }
    public bool HasSpace => OccupiedCount < Capacity;
    public string Display => $"Room {RoomNumber}  ({OccupiedCount}/{Capacity} occupied)";
    public override string ToString() => Display;
}

// ── Student search DTO ────────────────────────────────────────────────────────

public class AllocationStudentItem
{
    public int    Id              { get; set; }
    public string FullName        { get; set; } = string.Empty;
    public string AdmissionNumber { get; set; } = string.Empty;
    public string ClassInfo       { get; set; } = string.Empty;
    public string Initials        { get; set; } = string.Empty;
    public string AvatarColor     { get; set; } = "#2563EB";
    public int    AcademicYearId  { get; set; }
    public int    ClassGradeId    { get; set; }
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public class AllocationFormViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private int _presetStudentId;
    private int _existingAllotmentId;
    private HostelAllotment? _currentAllotment;
    private AcademicYear? _currentYear;

    // ── Step 1 filter backing data ────────────────────────────────────────────
    private List<AllocationStudentItem> _allStudents     = new();
    private List<ClassGrade>            _filterGrades    = new();
    private List<int>                   _filterFloorNums = new();
    private List<Room>                  _filterRooms     = new();
    private Dictionary<int, Room>       _studentRoomMap  = new();

    private static readonly string[] AvatarColors =
        { "#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2" };

    public AllocationFormViewModel(DatabaseService db)
    {
        _db = db;
        SearchResults    = new ObservableCollection<AllocationStudentItem>();
        _availableFloors = new List<string>();
        _floorNumbers    = new List<int>();
        _rooms           = new List<RoomPickerItem>();

        SelectStudentCommand = new Command<AllocationStudentItem>(SelectStudent);
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
        BackCommand = new Command(() =>
        {
            if (IsStep2 && !IsTransferMode && _presetStudentId == 0)
            {
                CurrentStep = 1;
                SelectedStudent = null;
            }
            else
            {
                Shell.Current.GoToAsync("..");
            }
        });
    }

    public void SetPresetStudentId(int id) => _presetStudentId = id;
    public void SetAllotmentId(int id) => _existingAllotmentId = id;

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand SelectStudentCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand BackCommand { get; }

    // ── Step management ───────────────────────────────────────────────────────

    private int _currentStep = 1;
    public int CurrentStep
    {
        get => _currentStep;
        set { SetProperty(ref _currentStep, value); OnPropertyChanged(nameof(IsStep1)); OnPropertyChanged(nameof(IsStep2)); }
    }
    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;

    // ── Mode ──────────────────────────────────────────────────────────────────

    private bool _isTransferMode;
    public bool IsTransferMode { get => _isTransferMode; set { SetProperty(ref _isTransferMode, value); OnPropertyChanged(nameof(PageTitle)); } }
    public string PageTitle => IsTransferMode ? "Transfer Room" : "Allot Hostel Room";

    private string _currentRoomDisplay = string.Empty;
    public string CurrentRoomDisplay { get => _currentRoomDisplay; set => SetProperty(ref _currentRoomDisplay, value); }

    private bool _hasCurrentAllotment;
    public bool HasCurrentAllotment { get => _hasCurrentAllotment; set => SetProperty(ref _hasCurrentAllotment, value); }

    // ── Step 1: Student list + filters ───────────────────────────────────────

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

    public ObservableCollection<AllocationStudentItem> SearchResults { get; }

    // ── Step 2: Allocation form ───────────────────────────────────────────────

    private AllocationStudentItem? _selectedStudent;
    public AllocationStudentItem? SelectedStudent
    {
        get => _selectedStudent;
        set { SetProperty(ref _selectedStudent, value); OnPropertyChanged(nameof(HasStudent)); }
    }
    public bool HasStudent => _selectedStudent != null;

    private bool _studentLocked;
    public bool StudentLocked { get => _studentLocked; set => SetProperty(ref _studentLocked, value); }

    // Floor / Room cascade
    private List<int> _floorNumbers;
    private List<string> _availableFloors;
    public List<string> AvailableFloors { get => _availableFloors; set => SetProperty(ref _availableFloors, value); }

    private string? _selectedFloor;
    public string? SelectedFloor
    {
        get => _selectedFloor;
        set
        {
            if (SetProperty(ref _selectedFloor, value) && value != null)
            {
                var idx = AvailableFloors.IndexOf(value);
                if (idx >= 0 && idx < _floorNumbers.Count)
                    ReloadRooms(_floorNumbers[idx]);
                else
                {
                    Rooms = new List<RoomPickerItem>();
                    SelectedRoom = null;
                }
            }
        }
    }

    private List<RoomPickerItem> _rooms;
    public List<RoomPickerItem> Rooms { get => _rooms; set => SetProperty(ref _rooms, value); }

    private RoomPickerItem? _selectedRoom;
    public RoomPickerItem? SelectedRoom { get => _selectedRoom; set => SetProperty(ref _selectedRoom, value); }

    private string? _bedNumber;
    public string? BedNumber { get => _bedNumber; set => SetProperty(ref _bedNumber, value); }

    private DateTime _allotmentDate = DateTime.Today;
    public DateTime AllotmentDate { get => _allotmentDate; set => SetProperty(ref _allotmentDate, value); }

    private string? _notes;
    public string? Notes { get => _notes; set => SetProperty(ref _notes, value); }

    // ── Status ────────────────────────────────────────────────────────────────

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); ((Command)SaveCommand).ChangeCanExecute(); }
    }
    public bool IsNotBusy => !IsBusy;

    private string? _statusMessage;
    public string? StatusMessage { get => _statusMessage; set { SetProperty(ref _statusMessage, value); OnPropertyChanged(nameof(HasError)); } }
    public bool HasError => !string.IsNullOrEmpty(StatusMessage);

    // ── Init ──────────────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        IsBusy = true;
        StatusMessage = null;
        try
        {
            _currentYear = await _db.GetCurrentAcademicYearAsync();
            await LoadFloorsAsync();

            if (_existingAllotmentId > 0)
            {
                // Transfer mode
                IsTransferMode = true;
                _currentAllotment = await _db.GetAllotmentAsync(_existingAllotmentId);
                if (_currentAllotment != null)
                {
                    var student = await _db.GetStudentAsync(_currentAllotment.StudentId);
                    if (student != null)
                    {
                        SelectedStudent = BuildStudentItem(student);
                        StudentLocked = true;
                    }
                    var room = await _db.GetRoomAsync(_currentAllotment.RoomId);
                    if (room != null)
                        CurrentRoomDisplay = $"Floor {room.Floor} • Room {room.RoomNumber}"
                            + (_currentAllotment.BedNumber != null ? $" • Bed {_currentAllotment.BedNumber}" : "");
                    HasCurrentAllotment = true;
                }
                CurrentStep = 2;
            }
            else if (_presetStudentId > 0)
            {
                // Pre-filled student (from student detail)
                var student = await _db.GetStudentAsync(_presetStudentId);
                if (student != null)
                {
                    SelectedStudent = BuildStudentItem(student);
                    StudentLocked = true;

                    // Check existing allocation
                    var existing = await _db.GetActiveAllotmentForStudentAsync(_presetStudentId);
                    if (existing != null)
                    {
                        var room = await _db.GetRoomAsync(existing.RoomId);
                        CurrentRoomDisplay = room != null
                            ? $"Floor {room.Floor} • Room {room.RoomNumber}"
                              + (existing.BedNumber != null ? $" • Bed {existing.BedNumber}" : "")
                            : "Existing allocation found";
                        HasCurrentAllotment = true;
                    }
                }
                CurrentStep = 2;
            }
            // else: step 1 (load student list)
            await LoadStudentsAsync();
        }
        finally { IsBusy = false; }
    }

    // ── Student list + filters ────────────────────────────────────────────────

    private async Task LoadStudentsAsync()
    {
        if (_currentYear == null) return;

        var gradesDict  = (await _db.GetClassGradesAsync(_currentYear.Id)).ToDictionary(g => g.Id);
        var students    = await _db.GetStudentsAsync(isActive: true);

        var allotments  = await _db.GetHostelAllotmentsAsync(activeOnly: true);
        var allRooms    = (await _db.GetAllRoomsAsync()).ToDictionary(r => r.Id);
        _studentRoomMap = allotments
            .Where(a => allRooms.ContainsKey(a.RoomId))
            .GroupBy(a => a.StudentId)
            .ToDictionary(g => g.Key, g => allRooms[g.First().RoomId]);

        _allStudents = students
            .Select(s => BuildStudentItem(s, gradesDict.ToDictionary(kv => kv.Key, kv => kv.Value.Name)))
            .ToList();

        _filterGrades     = gradesDict.Values.OrderBy(g => g.DisplayOrder).ToList();
        ClassFilterOptions = _filterGrades.Select(g => g.Name).Prepend("All Classes").ToList();

        _filterFloorNums  = await _db.GetAvailableFloorsAsync();
        FloorFilterOptions = _filterFloorNums.Select(f => $"Floor {f}").Prepend("All Floors").ToList();
        RoomFilterOptions  = new List<string> { "All Rooms" };

        // Reset all filters to "All …" (index 0) so Pickers display their default item
        _selectedClassIdx = 0; OnPropertyChanged(nameof(SelectedClassIdx));
        _selectedFloorIdx = 0; OnPropertyChanged(nameof(SelectedFloorIdx));
        _selectedRoomIdx  = 0; OnPropertyChanged(nameof(SelectedRoomIdx));

        ApplyFilters();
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
            filtered    = filtered.Where(s => s.ClassGradeId == gradeId);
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

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task LoadFloorsAsync()
    {
        _floorNumbers = await _db.GetAvailableFloorsAsync();
        AvailableFloors = _floorNumbers.Select(f => $"Floor {f}").ToList();
    }

    private async void ReloadRooms(int floor)
    {
        var rooms = await _db.GetRoomsByFloorAsync(floor);
        var allotments = await _db.GetHostelAllotmentsAsync(activeOnly: true);
        var occMap = allotments.GroupBy(a => a.RoomId).ToDictionary(g => g.Key, g => g.Count());

        Rooms = rooms.Select(r =>
        {
            occMap.TryGetValue(r.Id, out var occ);
            return new RoomPickerItem
            {
                Id = r.Id, RoomNumber = r.RoomNumber, Floor = r.Floor,
                Capacity = r.Capacity, OccupiedCount = occ, IsActive = r.IsActive
            };
        }).ToList();
        SelectedRoom = null;
    }

    private void SelectStudent(AllocationStudentItem item)
    {
        SelectedStudent = item;
        CurrentStep = 2;
    }

    private AllocationStudentItem BuildStudentItem(Student s, Dictionary<int, string>? grades = null)
    {
        string? clsVal = null;
        grades?.TryGetValue(s.ClassGradeId, out clsVal);
        var fi = s.FirstName.Length > 0 ? s.FirstName[0].ToString().ToUpperInvariant() : "";
        var li = s.LastName.Length > 0 ? s.LastName[0].ToString().ToUpperInvariant() : "";
        return new AllocationStudentItem
        {
            Id              = s.Id,
            FullName        = $"{s.FirstName} {s.LastName}".Trim(),
            AdmissionNumber = s.AdmissionNumber,
            ClassInfo       = clsVal ?? "—",
            Initials        = $"{fi}{li}",
            AvatarColor     = AvatarColors[Math.Abs((s.FirstName + s.LastName).GetHashCode()) % AvatarColors.Length],
            AcademicYearId  = s.AcademicYearId,
            ClassGradeId    = s.ClassGradeId
        };
    }

    // ── Save ──────────────────────────────────────────────────────────────────

    private async Task SaveAsync()
    {
        StatusMessage = null;

        if (SelectedStudent == null) { StatusMessage = "No student selected."; return; }
        if (SelectedRoom == null) { StatusMessage = "Please select a floor and room."; return; }

        IsBusy = true;
        try
        {
            // Fetch real room for validations
            var room = await _db.GetRoomAsync(SelectedRoom.Id);
            if (room == null || !room.IsActive)
            {
                StatusMessage = "Selected room is not active. Please choose another room.";
                return;
            }

            var bed = BedNumber?.Trim();

            // Bed number ≤ capacity
            if (!string.IsNullOrEmpty(bed))
            {
                if (int.TryParse(bed, out var bedNum) && bedNum > room.Capacity)
                {
                    StatusMessage = $"Bed {bedNum} exceeds this room's capacity of {room.Capacity}.";
                    return;
                }
                // Bed not occupied (excluding current allotment in transfer mode)
                var bedOccupied = await _db.IsBedOccupiedAsync(
                    room.Id, bed, _existingAllotmentId > 0 ? _existingAllotmentId : null);
                if (bedOccupied)
                {
                    StatusMessage = $"Bed {bed} in this room is already occupied.";
                    return;
                }
            }

            // Room capacity check
            var occupiedCount = await _db.GetOccupiedBedCountAsync(room.Id);
            var effectiveOccupied = _existingAllotmentId > 0
                ? occupiedCount - 1  // current allotment will be vacated
                : occupiedCount;
            if (effectiveOccupied >= room.Capacity)
            {
                StatusMessage = "This room is at full capacity. Please choose another room.";
                return;
            }

            // Student has no other active allocation (unless we are doing transfer, which we'll archive first)
            if (!IsTransferMode)
            {
                var existingAllot = await _db.GetActiveAllotmentForStudentAsync(SelectedStudent.Id);
                if (existingAllot != null)
                {
                    var existingRoom = await _db.GetRoomAsync(existingAllot.RoomId);
                    var roomDesc     = existingRoom != null
                        ? $"Room {existingRoom.RoomNumber} (Floor {existingRoom.Floor})"
                        : "another room";

                    var confirmed = await Shell.Current.DisplayAlert(
                        "Already Allocated",
                        $"{SelectedStudent.FullName} is currently in {roomDesc}.\n\nDo you want to transfer them to the selected room?",
                        "Yes, Transfer", "Cancel");

                    if (!confirmed) return;

                    // Switch to transfer mode so the archive step runs below
                    IsTransferMode       = true;
                    _existingAllotmentId = existingAllot.Id;
                    _currentAllotment    = existingAllot;
                }
            }

            var yearId = SelectedStudent.AcademicYearId > 0
                ? SelectedStudent.AcademicYearId
                : (_currentYear?.Id ?? 0);

            // Archive current allotment (transfer mode)
            if (IsTransferMode && _currentAllotment != null)
            {
                _currentAllotment.VacatingDate = AllotmentDate.AddDays(-1);
                _currentAllotment.IsActive = false;
                await _db.SaveHostelAllotmentAsync(_currentAllotment);
            }

            // Create new allotment
            await _db.SaveHostelAllotmentAsync(new HostelAllotment
            {
                StudentId      = SelectedStudent.Id,
                RoomId         = SelectedRoom.Id,
                BedNumber      = string.IsNullOrEmpty(bed) ? null : bed,
                AllotmentDate  = AllotmentDate,
                IsActive       = true,
                AcademicYearId = yearId,
                Notes          = Notes?.Trim(),
                CreatedAt      = DateTime.Now
            });

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Save failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }
}
