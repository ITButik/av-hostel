using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Students;

public class StudentDetailViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private int _studentId;
    private Student? _student;

    private static readonly string[] AvatarColors =
        { "#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2", "#DB2777", "#65A30D" };

    public StudentDetailViewModel(DatabaseService db)
    {
        _db = db;
        EditCommand = new Command(async () =>
            await Shell.Current.GoToAsync($"studentadmission?studentId={_studentId}"));
        CollectFeeCommand = new Command(async () =>
            await Shell.Current.GoToAsync("//fees"));
        TransferCommand = new Command(async () => await TransferAsync(), () => _student?.IsActive == true);
        PromoteCommand = new Command(async () => await PromoteAsync(), () => _student?.IsActive == true);
        DeactivateCommand = new Command(async () => await ToggleActiveAsync(), () => _student != null);
    }

    public void SetStudentId(int id) => _studentId = id;

    public ICommand EditCommand { get; }
    public ICommand CollectFeeCommand { get; }
    public ICommand TransferCommand { get; }
    public ICommand PromoteCommand { get; }
    public ICommand DeactivateCommand { get; }

    // ── Display properties ────────────────────────────────────────────────────

    private string _fullName = string.Empty;
    public string FullName { get => _fullName; set => SetProperty(ref _fullName, value); }

    private string _initials = string.Empty;
    public string Initials { get => _initials; set => SetProperty(ref _initials, value); }

    private string _admissionNumber = string.Empty;
    public string AdmissionNumber { get => _admissionNumber; set => SetProperty(ref _admissionNumber, value); }

    private string _className = string.Empty;
    public string ClassName { get => _className; set => SetProperty(ref _className, value); }

    private string _sectionName = string.Empty;
    public string SectionName { get => _sectionName; set => SetProperty(ref _sectionName, value); }

    private string _rollNumber = string.Empty;
    public string RollNumber { get => _rollNumber; set => SetProperty(ref _rollNumber, value); }

    private string _dateOfBirth = string.Empty;
    public string DateOfBirth { get => _dateOfBirth; set => SetProperty(ref _dateOfBirth, value); }

    private string _gender = string.Empty;
    public string Gender { get => _gender; set => SetProperty(ref _gender, value); }

    private string _bloodGroup = string.Empty;
    public string BloodGroup { get => _bloodGroup; set => SetProperty(ref _bloodGroup, value); }

    private string _category = string.Empty;
    public string Category { get => _category; set => SetProperty(ref _category, value); }

    private string _phone = string.Empty;
    public string Phone { get => _phone; set => SetProperty(ref _phone, value); }

    private string _email = string.Empty;
    public string Email { get => _email; set => SetProperty(ref _email, value); }

    private string _fatherName = string.Empty;
    public string FatherName { get => _fatherName; set => SetProperty(ref _fatherName, value); }

    private string _fatherPhone = string.Empty;
    public string FatherPhone { get => _fatherPhone; set => SetProperty(ref _fatherPhone, value); }

    private string _motherName = string.Empty;
    public string MotherName { get => _motherName; set => SetProperty(ref _motherName, value); }

    private string _motherPhone = string.Empty;
    public string MotherPhone { get => _motherPhone; set => SetProperty(ref _motherPhone, value); }

    private string _emergencyContact = string.Empty;
    public string EmergencyContact { get => _emergencyContact; set => SetProperty(ref _emergencyContact, value); }

    private string _address = string.Empty;
    public string Address { get => _address; set => SetProperty(ref _address, value); }

    private string _academicYear = string.Empty;
    public string AcademicYear { get => _academicYear; set => SetProperty(ref _academicYear, value); }

    private string _admissionDate = string.Empty;
    public string AdmissionDate { get => _admissionDate; set => SetProperty(ref _admissionDate, value); }

    private bool _isActive;
    public bool IsActive
    {
        get => _isActive;
        set
        {
            SetProperty(ref _isActive, value);
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(DeactivateText));
        }
    }
    public string StatusText => IsActive ? "Active" : "Inactive";
    public string DeactivateText => IsActive ? "Deactivate" : "Activate";

    private bool _isHostelResident;
    public bool IsHostelResident
    {
        get => _isHostelResident;
        set { SetProperty(ref _isHostelResident, value); OnPropertyChanged(nameof(HasHostelInfo)); }
    }
    public bool HasHostelInfo => IsHostelResident && !string.IsNullOrEmpty(HostelRoom);

    private string _hostelRoom = string.Empty;
    public string HostelRoom
    {
        get => _hostelRoom;
        set { SetProperty(ref _hostelRoom, value); OnPropertyChanged(nameof(HasHostelInfo)); }
    }

    private string _hostelBed = string.Empty;
    public string HostelBed { get => _hostelBed; set => SetProperty(ref _hostelBed, value); }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;

    private string _avatarColor = "#2563EB";
    public string AvatarColor { get => _avatarColor; set => SetProperty(ref _avatarColor, value); }

    private string? _notes;
    public string? Notes { get => _notes; set => SetProperty(ref _notes, value); }

    private bool _hasNotes;
    public bool HasNotes { get => _hasNotes; set => SetProperty(ref _hasNotes, value); }

    // ── Load ──────────────────────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        if (_studentId == 0) return;
        IsBusy = true;
        try
        {
            _student = await _db.GetStudentAsync(_studentId);
            if (_student == null) return;

            FullName = $"{_student.FirstName} {_student.LastName}".Trim();
            Initials = BuildInitials(_student.FirstName, _student.LastName);
            AdmissionNumber = _student.AdmissionNumber;
            IsActive = _student.IsActive;
            IsHostelResident = _student.IsHostelResident;

            var years = await _db.GetAcademicYearsAsync();
            AcademicYear = years.FirstOrDefault(y => y.Id == _student.AcademicYearId)?.Name ?? "—";

            var grades = await _db.GetClassGradesAsync(_student.AcademicYearId);
            ClassName = grades.FirstOrDefault(g => g.Id == _student.ClassGradeId)?.Name ?? "—";

            if (_student.SectionId.HasValue)
            {
                var sections = await _db.GetSectionsAsync(_student.ClassGradeId);
                SectionName = sections.FirstOrDefault(s => s.Id == _student.SectionId)?.Name ?? "—";
            }
            else SectionName = "—";

            RollNumber = _student.RollNumber ?? "—";
            DateOfBirth = _student.DateOfBirth != default
                ? _student.DateOfBirth.ToString("dd MMM yyyy")
                : "—";
            Gender = _student.Gender ?? "—";
            BloodGroup = _student.BloodGroup ?? "—";
            Category = _student.Category ?? "—";
            Phone = _student.Phone ?? "—";
            Email = _student.Email ?? "—";
            FatherName = _student.FatherName ?? "—";
            FatherPhone = _student.FatherPhone ?? "—";
            MotherName = _student.MotherName ?? "—";
            MotherPhone = _student.MotherPhone ?? "—";
            EmergencyContact = _student.EmergencyContact ?? "—";

            var addrParts = new[] { _student.Address, _student.City, _student.State, _student.PinCode }
                .Where(p => !string.IsNullOrWhiteSpace(p));
            Address = string.Join(", ", addrParts) is { Length: > 0 } a ? a : "—";

            AdmissionDate = _student.AdmissionDate.ToString("dd MMM yyyy");
            Notes = _student.Notes;
            HasNotes = !string.IsNullOrWhiteSpace(_student.Notes);

            if (_student.IsHostelResident)
            {
                var allotment = await _db.GetActiveAllotmentForStudentAsync(_studentId);
                if (allotment != null)
                {
                    var rooms = await _db.GetRoomsAsync();
                    var room = rooms.FirstOrDefault(r => r.Id == allotment.RoomId);
                    HostelRoom = room != null
                        ? $"Floor {room.Floor} — Room {room.RoomNumber}"
                        : "—";
                    HostelBed = allotment.BedNumber ?? "—";
                }
            }

            AvatarColor = AvatarColors[Math.Abs(FullName.GetHashCode()) % AvatarColors.Length];

            ((Command)TransferCommand).ChangeCanExecute();
            ((Command)PromoteCommand).ChangeCanExecute();
            ((Command)DeactivateCommand).ChangeCanExecute();
        }
        finally { IsBusy = false; }
    }

    // ── Actions ───────────────────────────────────────────────────────────────

    private async Task ToggleActiveAsync()
    {
        if (_student == null) return;
        var action = _student.IsActive ? "deactivate" : "activate";
        bool confirmed = await Shell.Current.DisplayAlert(
            "Confirm",
            $"Are you sure you want to {action} {FullName}?",
            "Yes", "No");
        if (!confirmed) return;

        _student.IsActive = !_student.IsActive;
        await _db.SaveStudentAsync(_student);
        IsActive = _student.IsActive;
        ((Command)PromoteCommand).ChangeCanExecute();
        ((Command)TransferCommand).ChangeCanExecute();
    }

    private async Task PromoteAsync()
    {
        if (_student == null) return;
        bool confirmed = await Shell.Current.DisplayAlert(
            "Promote Student",
            $"Promote {FullName} to the next class? You will be taken to the edit form to select the new class.",
            "Proceed", "Cancel");
        if (!confirmed) return;
        await Shell.Current.GoToAsync($"studentadmission?studentId={_studentId}");
    }

    private async Task TransferAsync()
    {
        if (_student == null) return;
        bool confirmed = await Shell.Current.DisplayAlert(
            "Transfer / TC",
            $"Issue a Transfer Certificate for {FullName}? This will mark the student as inactive.",
            "Issue TC", "Cancel");
        if (!confirmed) return;

        _student.IsActive = false;
        _student.Notes = (string.IsNullOrWhiteSpace(_student.Notes) ? "" : _student.Notes + "\n")
            + $"TC issued on {DateTime.Now:dd MMM yyyy}.";
        await _db.SaveStudentAsync(_student);
        IsActive = false;
        Notes = _student.Notes;
        ((Command)PromoteCommand).ChangeCanExecute();
        ((Command)TransferCommand).ChangeCanExecute();
        ((Command)DeactivateCommand).ChangeCanExecute();
    }

    private static string BuildInitials(string first, string last)
    {
        var a = first.Length > 0 ? first[0].ToString().ToUpperInvariant() : "";
        var b = last.Length > 0 ? last[0].ToString().ToUpperInvariant() : "";
        return $"{a}{b}";
    }
}
