using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Hostel;

public class RoomFormViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private int _roomId;

    public RoomFormViewModel(DatabaseService db)
    {
        _db = db;
        SaveCommand   = new Command(async () => await SaveAsync(),   () => !IsBusy);
        DeleteCommand = new Command(async () => await DeleteAsync(), () => !IsBusy && IsEditMode);
    }

    public void SetRoomId(int id)
    {
        _roomId = id;
        OnPropertyChanged(nameof(IsEditMode));
        ((Command)DeleteCommand).ChangeCanExecute();
    }

    public ICommand SaveCommand   { get; }
    public ICommand DeleteCommand { get; }

    public bool IsEditMode  => _roomId > 0;

    // ── Statics ───────────────────────────────────────────────────────────────

    public static List<string> RoomTypeOptions { get; } = new()
        { RoomTypes.Single, RoomTypes.Double, RoomTypes.Triple, RoomTypes.Sharing };

    // ── Form fields ───────────────────────────────────────────────────────────

    private string _floorText = string.Empty;
    public string FloorText { get => _floorText; set => SetProperty(ref _floorText, value); }

    private string _roomNumber = string.Empty;
    public string RoomNumber { get => _roomNumber; set => SetProperty(ref _roomNumber, value); }

    private string? _selectedType = RoomTypes.Sharing;
    public string? SelectedType { get => _selectedType; set => SetProperty(ref _selectedType, value); }

    private string _capacityText = "4";
    public string CapacityText { get => _capacityText; set => SetProperty(ref _capacityText, value); }

    private bool _isActive = true;
    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }

    private string? _notes;
    public string? Notes { get => _notes; set => SetProperty(ref _notes, value); }

    // ── State ─────────────────────────────────────────────────────────────────

    private string _pageTitle = "Add Room";
    public string PageTitle { get => _pageTitle; set => SetProperty(ref _pageTitle, value); }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            SetProperty(ref _isBusy, value);
            OnPropertyChanged(nameof(IsNotBusy));
            ((Command)SaveCommand).ChangeCanExecute();
            ((Command)DeleteCommand).ChangeCanExecute();
        }
    }
    public bool IsNotBusy => !_isBusy;

    private string? _statusMessage;
    public string? StatusMessage { get => _statusMessage; set { SetProperty(ref _statusMessage, value); OnPropertyChanged(nameof(HasStatus)); } }
    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    private bool _isSuccess;
    public bool IsSuccess { get => _isSuccess; set => SetProperty(ref _isSuccess, value); }

    // ── Init ──────────────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        if (_roomId > 0)
        {
            PageTitle = "Edit Room";
            var room = await _db.GetRoomAsync(_roomId);
            if (room != null)
            {
                FloorText    = room.Floor.ToString();
                RoomNumber   = room.RoomNumber;
                SelectedType = room.RoomType;
                CapacityText = room.Capacity.ToString();
                IsActive     = room.IsActive;
                Notes        = room.Notes;
            }
        }
    }

    // ── Save ──────────────────────────────────────────────────────────────────

    private async Task SaveAsync()
    {
        StatusMessage = null;

        if (!int.TryParse(FloorText, out var floor) || floor < 1)
        {
            StatusMessage = "Please enter a valid floor number (1 or above).";
            return;
        }
        if (string.IsNullOrWhiteSpace(RoomNumber))
        {
            StatusMessage = "Room number is required.";
            return;
        }
        if (!int.TryParse(CapacityText, out var capacity) || capacity < 1 || capacity > 20)
        {
            StatusMessage = "Capacity must be between 1 and 20.";
            return;
        }

        IsBusy = true;
        try
        {
            Room room;
            if (_roomId > 0)
            {
                room = await _db.GetRoomAsync(_roomId) ?? new Room { Id = _roomId };
            }
            else
            {
                var block = await _db.GetOrCreateDefaultBlockAsync();
                room = new Room { BlockId = block.Id, CreatedAt = DateTime.Now };
            }

            room.Floor      = floor;
            room.RoomNumber = RoomNumber.Trim();
            room.RoomType   = SelectedType ?? RoomTypes.Sharing;
            room.Capacity   = capacity;
            room.IsActive   = IsActive;
            room.Notes      = Notes?.Trim();

            await _db.SaveRoomAsync(room);

            IsSuccess = true;
            StatusMessage = "Room saved.";
            await Task.Delay(1200);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            IsSuccess = false;
            StatusMessage = $"Save failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    // ── Delete ────────────────────────────────────────────────────────────────

    private async Task DeleteAsync()
    {
        var room = await _db.GetRoomAsync(_roomId);
        if (room == null) return;

        // Block delete if the room has active occupants
        var occupied = await _db.GetOccupiedBedCountAsync(_roomId);
        if (occupied > 0)
        {
            await Shell.Current.DisplayAlert(
                "Cannot Delete",
                $"Room {room.RoomNumber} has {occupied} active occupant{(occupied == 1 ? "" : "s")}. " +
                "Please vacate all beds before deleting this room.",
                "OK");
            return;
        }

        var confirmed = await Shell.Current.DisplayAlert(
            "Delete Room",
            $"Delete Room {room.RoomNumber} (Floor {room.Floor})? This cannot be undone.",
            "Delete", "Cancel");
        if (!confirmed) return;

        IsBusy = true;
        try
        {
            await _db.DeleteRoomAsync(room);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            IsSuccess     = false;
            StatusMessage = $"Delete failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }
}
