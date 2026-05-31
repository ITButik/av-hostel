using System.Collections.ObjectModel;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Hostel;

// ── Display DTOs ──────────────────────────────────────────────────────────────

public class RoomDisplayItem
{
    public int Id { get; set; }
    public int Floor { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public string RoomType { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int OccupiedCount { get; set; }
    public bool IsActive { get; set; }
    public string FloorRoom => $"Floor {Floor}  •  Room {RoomNumber}";
    public string OccupancyDisplay => $"{OccupiedCount} / {Capacity} beds occupied";
    public int VacantBeds => Capacity - OccupiedCount;
    public bool HasVacancy => VacantBeds > 0;
}

public class AllocationDisplayItem
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public string AvatarColor { get; set; } = "#2563EB";
    public string AdmissionNumber { get; set; } = string.Empty;
    public string RoomDisplay { get; set; } = string.Empty;
    public string BedDisplay { get; set; } = string.Empty;
    public string AllotmentDateDisplay { get; set; } = string.Empty;
    public bool HasBed => !string.IsNullOrEmpty(BedDisplay);
}

// ── ViewModel ─────────────────────────────────────────────────────────────────

public class HostelPageViewModel : ObservableObject
{
    private readonly DatabaseService _db;

    private static readonly string[] AvatarColors =
        { "#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2" };

    public HostelPageViewModel(DatabaseService db)
    {
        _db = db;
        Rooms = new ObservableCollection<RoomDisplayItem>();
        Allocations = new ObservableCollection<AllocationDisplayItem>();

        AddRoomCommand = new Command(async () =>
            await Shell.Current.GoToAsync("roomform"));
        EditRoomCommand = new Command<RoomDisplayItem>(async r =>
            await Shell.Current.GoToAsync($"roomform?roomId={r.Id}"));
        AddAllocationCommand = new Command(async () =>
            await Shell.Current.GoToAsync("allocationform"));
        TransferCommand = new Command<AllocationDisplayItem>(async a =>
            await Shell.Current.GoToAsync($"allocationform?allocationId={a.Id}"));
        TabCommand = new Command<string>(t =>
        {
            SelectedTab = t;
            OnPropertyChanged(nameof(IsRoomsTab));
            OnPropertyChanged(nameof(IsAllocationsTab));
        });
    }

    public ICommand AddRoomCommand { get; }
    public ICommand EditRoomCommand { get; }
    public ICommand AddAllocationCommand { get; }
    public ICommand TransferCommand { get; }
    public ICommand TabCommand { get; }

    // ── Dashboard ─────────────────────────────────────────────────────────────

    private string _totalRooms = "0";
    public string TotalRooms { get => _totalRooms; set => SetProperty(ref _totalRooms, value); }

    private string _occupiedBeds = "0";
    public string OccupiedBeds { get => _occupiedBeds; set => SetProperty(ref _occupiedBeds, value); }

    private string _vacantBeds = "0";
    public string VacantBeds { get => _vacantBeds; set => SetProperty(ref _vacantBeds, value); }

    private string _occupancyPercent = "0%";
    public string OccupancyPercent { get => _occupancyPercent; set => SetProperty(ref _occupancyPercent, value); }

    private string _hostelFeePending = "₹0";
    public string HostelFeePending { get => _hostelFeePending; set => SetProperty(ref _hostelFeePending, value); }

    // ── Tab state ─────────────────────────────────────────────────────────────

    private string _selectedTab = "Rooms";
    public string SelectedTab { get => _selectedTab; set => SetProperty(ref _selectedTab, value); }
    public bool IsRoomsTab => SelectedTab == "Rooms";
    public bool IsAllocationsTab => SelectedTab == "Allocations";

    // ── Lists ─────────────────────────────────────────────────────────────────

    public ObservableCollection<RoomDisplayItem> Rooms { get; }
    public ObservableCollection<AllocationDisplayItem> Allocations { get; }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;

    private bool _isRoomsEmpty;
    public bool IsRoomsEmpty { get => _isRoomsEmpty; set => SetProperty(ref _isRoomsEmpty, value); }

    private bool _isAllocationsEmpty;
    public bool IsAllocationsEmpty { get => _isAllocationsEmpty; set => SetProperty(ref _isAllocationsEmpty, value); }

    // ── Load ──────────────────────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var year = await _db.GetCurrentAcademicYearAsync();
            var allRooms = await _db.GetRoomsAsync();        // active rooms
            var allotments = await _db.GetHostelAllotmentsAsync(
                academicYearId: year?.Id, activeOnly: true);

            // Dashboard stats
            int totalCapacity = allRooms.Sum(r => r.Capacity);
            int occupied = allotments.Count;
            int vacant = totalCapacity - occupied;
            int pct = totalCapacity > 0 ? (int)((occupied * 100.0) / totalCapacity) : 0;

            TotalRooms      = allRooms.Count.ToString();
            OccupiedBeds    = occupied.ToString();
            VacantBeds      = vacant.ToString();
            OccupancyPercent = $"{pct}%";

            // Hostel fee pending
            if (year != null)
            {
                var cats = await _db.GetFeeCategoriesAsync(activeOnly: false);
                var hostelCat = cats.FirstOrDefault(c => c.IsHostelFee);
                if (hostelCat != null)
                {
                    var txns = await _db.GetFeeTransactionsAsync(academicYearId: year.Id);
                    var pending = txns
                        .Where(t => t.FeeCategoryId == hostelCat.Id &&
                               (t.Status == FeeStatus.Pending || t.Status == FeeStatus.Partial || t.Status == FeeStatus.Overdue))
                        .Sum(t => t.Amount - t.PaidAmount);
                    HostelFeePending = $"₹{pending:N0}";
                }
            }

            // Rooms list (all including inactive)
            var allRoomsIncl = await _db.GetAllRoomsAsync();
            var occupancyMap = allotments.GroupBy(a => a.RoomId)
                                         .ToDictionary(g => g.Key, g => g.Count());

            Rooms.Clear();
            foreach (var r in allRoomsIncl)
            {
                occupancyMap.TryGetValue(r.Id, out var occ);
                Rooms.Add(new RoomDisplayItem
                {
                    Id           = r.Id,
                    Floor        = r.Floor,
                    RoomNumber   = r.RoomNumber,
                    RoomType     = r.RoomType,
                    Capacity     = r.Capacity,
                    OccupiedCount = occ,
                    IsActive     = r.IsActive
                });
            }
            IsRoomsEmpty = Rooms.Count == 0;

            // Allocations list
            var students = (await _db.GetStudentsAsync()).ToDictionary(s => s.Id);
            var roomMap = allRoomsIncl.ToDictionary(r => r.Id);

            Allocations.Clear();
            foreach (var a in allotments)
            {
                students.TryGetValue(a.StudentId, out var stu);
                roomMap.TryGetValue(a.RoomId, out var room);
                var name = stu != null ? $"{stu.FirstName} {stu.LastName}".Trim() : "—";
                var fi = stu?.FirstName?.Length > 0 ? stu.FirstName[0].ToString().ToUpperInvariant() : "";
                var li = stu?.LastName?.Length > 0 ? stu.LastName[0].ToString().ToUpperInvariant() : "";
                Allocations.Add(new AllocationDisplayItem
                {
                    Id                  = a.Id,
                    StudentId           = a.StudentId,
                    StudentName         = name,
                    Initials            = $"{fi}{li}",
                    AvatarColor         = AvatarColors[Math.Abs(name.GetHashCode()) % AvatarColors.Length],
                    AdmissionNumber     = stu?.AdmissionNumber ?? "—",
                    RoomDisplay         = room != null ? $"Floor {room.Floor} • Room {room.RoomNumber}" : "—",
                    BedDisplay          = a.BedNumber ?? string.Empty,
                    AllotmentDateDisplay = a.AllotmentDate.ToString("dd MMM yyyy")
                });
            }
            IsAllocationsEmpty = Allocations.Count == 0;
        }
        finally { IsBusy = false; }
    }
}
