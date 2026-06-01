using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Students;

public class StudentAdmissionViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private int _studentId;

    public StudentAdmissionViewModel(DatabaseService db)
    {
        _db = db;
        _academicYears = new List<AcademicYear>();
        _classGrades = new List<ClassGrade>();
        _sections = new List<Section>();
        _rooms = new List<Room>();

        NextCommand = new Command(async () => await NextAsync(), () => !IsBusy);
        PreviousCommand = new Command(GoBack, () => CurrentStep > 1 && !IsBusy);
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy);
    }

    public void SetStudentId(int id) => _studentId = id;

    // ── Step ──────────────────────────────────────────────────────────────────

    private int _currentStep = 1;
    public int CurrentStep
    {
        get => _currentStep;
        set
        {
            SetProperty(ref _currentStep, value);
            OnPropertyChanged(nameof(IsStep1));
            OnPropertyChanged(nameof(IsStep2));
            OnPropertyChanged(nameof(IsStep3));
            OnPropertyChanged(nameof(Step2Reached));
            OnPropertyChanged(nameof(Step3Reached));
            OnPropertyChanged(nameof(IsLastStep));
            OnPropertyChanged(nameof(IsNotLastStep));
            OnPropertyChanged(nameof(CanGoBack));
            OnPropertyChanged(nameof(StepTitle));
            ((Command)NextCommand).ChangeCanExecute();
            ((Command)PreviousCommand).ChangeCanExecute();
            ((Command)SaveCommand).ChangeCanExecute();
        }
    }

    public bool IsStep1 => CurrentStep == 1;
    public bool IsStep2 => CurrentStep == 2;
    public bool IsStep3 => CurrentStep == 3;
    public bool Step2Reached => CurrentStep >= 2;
    public bool Step3Reached => CurrentStep >= 3;
    public bool IsLastStep => CurrentStep == 3;
    public bool IsNotLastStep => CurrentStep < 3;
    public bool CanGoBack => CurrentStep > 1;
    public string StepTitle => CurrentStep switch { 1 => "Personal Information", 2 => "Parent & Address", _ => "Academic & Hostel" };

    public ICommand NextCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand SaveCommand { get; }

    // ── UI state ──────────────────────────────────────────────────────────────

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            SetProperty(ref _isBusy, value);
            OnPropertyChanged(nameof(IsNotBusy));
            ((Command)NextCommand).ChangeCanExecute();
            ((Command)PreviousCommand).ChangeCanExecute();
            ((Command)SaveCommand).ChangeCanExecute();
        }
    }
    public bool IsNotBusy => !IsBusy;

    private string? _statusMessage;
    public string? StatusMessage
    {
        get => _statusMessage;
        set { SetProperty(ref _statusMessage, value); OnPropertyChanged(nameof(HasError)); }
    }
    public bool HasError => !string.IsNullOrEmpty(StatusMessage);

    private string _pageTitle = "New Admission";
    public string PageTitle { get => _pageTitle; set => SetProperty(ref _pageTitle, value); }

    // ── Step 1: Personal ──────────────────────────────────────────────────────

    private string _firstName = string.Empty;
    public string FirstName { get => _firstName; set => SetProperty(ref _firstName, value); }

    private string _lastName = string.Empty;
    public string LastName { get => _lastName; set => SetProperty(ref _lastName, value); }

    private DateTime _dateOfBirth = DateTime.Now.AddYears(-12);
    public DateTime DateOfBirth { get => _dateOfBirth; set => SetProperty(ref _dateOfBirth, value); }

    public static List<string> GenderOptions { get; } = new() { "Male", "Female", "Other" };
    public static List<string> BloodGroupOptions { get; } = new() { "A+", "A-", "B+", "B-", "O+", "O-", "AB+", "AB-" };
    public static List<string> CategoryOptions { get; } = new() { "General", "OBC", "SC", "ST", "EWS" };

    private string? _gender;
    public string? Gender { get => _gender; set => SetProperty(ref _gender, value); }

    private string? _bloodGroup;
    public string? BloodGroup { get => _bloodGroup; set => SetProperty(ref _bloodGroup, value); }

    private string? _religion;
    public string? Religion { get => _religion; set => SetProperty(ref _religion, value); }

    private string? _category;
    public string? Category { get => _category; set => SetProperty(ref _category, value); }

    private string? _aadhar;
    public string? AadharNumber { get => _aadhar; set => SetProperty(ref _aadhar, value); }

    private string? _phone;
    public string? Phone { get => _phone; set => SetProperty(ref _phone, value); }

    private string? _email;
    public string? Email { get => _email; set => SetProperty(ref _email, value); }

    private string? _previousSchool;
    public string? PreviousSchool { get => _previousSchool; set => SetProperty(ref _previousSchool, value); }

    // ── Step 2: Parent & Address ──────────────────────────────────────────────

    private string? _fatherName;
    public string? FatherName { get => _fatherName; set => SetProperty(ref _fatherName, value); }

    private string? _fatherPhone;
    public string? FatherPhone { get => _fatherPhone; set => SetProperty(ref _fatherPhone, value); }

    private string? _fatherOccupation;
    public string? FatherOccupation { get => _fatherOccupation; set => SetProperty(ref _fatherOccupation, value); }

    private string? _motherName;
    public string? MotherName { get => _motherName; set => SetProperty(ref _motherName, value); }

    private string? _motherPhone;
    public string? MotherPhone { get => _motherPhone; set => SetProperty(ref _motherPhone, value); }

    private string? _emergencyContact;
    public string? EmergencyContact { get => _emergencyContact; set => SetProperty(ref _emergencyContact, value); }

    private string? _address;
    public string? Address { get => _address; set => SetProperty(ref _address, value); }

    private string? _city;
    public string? City { get => _city; set => SetProperty(ref _city, value); }

    private string? _state;
    public string? State { get => _state; set => SetProperty(ref _state, value); }

    private string? _pinCode;
    public string? PinCode { get => _pinCode; set => SetProperty(ref _pinCode, value); }

    // ── Step 3: Academic & Hostel ─────────────────────────────────────────────

    private List<AcademicYear> _academicYears;
    public List<AcademicYear> AcademicYears { get => _academicYears; set => SetProperty(ref _academicYears, value); }

    private List<ClassGrade> _classGrades;
    public List<ClassGrade> ClassGrades { get => _classGrades; set => SetProperty(ref _classGrades, value); }

    private List<Section> _sections;
    public List<Section> Sections { get => _sections; set => SetProperty(ref _sections, value); }

    private List<int> _floorNumbers = new();

    private List<string> _availableFloors = new();
    public List<string> AvailableFloors { get => _availableFloors; set => SetProperty(ref _availableFloors, value); }

    private List<Room> _rooms;
    public List<Room> Rooms { get => _rooms; set => SetProperty(ref _rooms, value); }

    private AcademicYear? _selectedYear;
    public AcademicYear? SelectedYear
    {
        get => _selectedYear;
        set
        {
            if (SetProperty(ref _selectedYear, value) && value != null)
                ReloadClassGrades(value.Id);
        }
    }

    private ClassGrade? _selectedGrade;
    public ClassGrade? SelectedGrade
    {
        get => _selectedGrade;
        set
        {
            if (SetProperty(ref _selectedGrade, value))
            {
                if (value != null) ReloadSections(value.Id);
                else { Sections = new List<Section>(); SelectedSection = null; }
            }
        }
    }

    private Section? _selectedSection;
    public Section? SelectedSection { get => _selectedSection; set => SetProperty(ref _selectedSection, value); }

    private string? _rollNumber;
    public string? RollNumber { get => _rollNumber; set => SetProperty(ref _rollNumber, value); }

    private DateTime _admissionDate = DateTime.Now;
    public DateTime AdmissionDate { get => _admissionDate; set => SetProperty(ref _admissionDate, value); }

    private bool _isHostelResident;
    public bool IsHostelResident
    {
        get => _isHostelResident;
        set { SetProperty(ref _isHostelResident, value); OnPropertyChanged(nameof(ShowHostelFields)); OnPropertyChanged(nameof(ShowHostelFeeField)); }
    }
    public bool ShowHostelFields => IsHostelResident;

    private string? _selectedFloor;
    public string? SelectedFloor
    {
        get => _selectedFloor;
        set
        {
            if (SetProperty(ref _selectedFloor, value))
            {
                var idx = AvailableFloors.IndexOf(value ?? "");
                if (idx >= 0 && idx < _floorNumbers.Count)
                    ReloadRoomsByFloor(_floorNumbers[idx]);
                else
                {
                    Rooms = new List<Room>();
                    SelectedRoom = null;
                }
            }
        }
    }

    private Room? _selectedRoom;
    public Room? SelectedRoom { get => _selectedRoom; set => SetProperty(ref _selectedRoom, value); }

    private string? _bedNumber;
    public string? BedNumber { get => _bedNumber; set => SetProperty(ref _bedNumber, value); }

    private string? _notes;
    public string? Notes { get => _notes; set => SetProperty(ref _notes, value); }

    private string _monthlyTuitionFeeText = "0";
    public string MonthlyTuitionFeeText
    { get => _monthlyTuitionFeeText; set => SetProperty(ref _monthlyTuitionFeeText, value); }

    private string _monthlyHostelFeeText = "0";
    public string MonthlyHostelFeeText
    { get => _monthlyHostelFeeText; set => SetProperty(ref _monthlyHostelFeeText, value); }

    public bool ShowHostelFeeField => IsHostelResident;

    // ── Async-void reload helpers (reactive to picker selection) ─────────────

    private async void ReloadClassGrades(int yearId)
    {
        ClassGrades = await _db.GetClassGradesAsync(yearId);
        SelectedGrade = null;
    }

    private async void ReloadSections(int gradeId)
    {
        Sections = await _db.GetSectionsAsync(gradeId);
        SelectedSection = null;
    }

    private async Task LoadFloorsAsync()
    {
        _floorNumbers = await _db.GetAvailableFloorsAsync();
        AvailableFloors = _floorNumbers.Select(f => $"Floor {f}").ToList();
    }

    private async void ReloadRoomsByFloor(int floor)
    {
        Rooms = await _db.GetRoomsByFloorAsync(floor);
        SelectedRoom = null;
    }

    // ── Init ──────────────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        IsBusy = true;
        StatusMessage = null;
        CurrentStep = 1;
        try
        {
            AcademicYears = await _db.GetAcademicYearsAsync();
            await LoadFloorsAsync();

            if (_studentId > 0)
            {
                PageTitle = "Edit Student";
                var s = await _db.GetStudentAsync(_studentId);
                if (s != null) await PopulateAsync(s);
            }
            else
            {
                PageTitle = "New Admission";
                ResetFields();
                var cur = AcademicYears.FirstOrDefault(y => y.IsCurrent) ?? AcademicYears.FirstOrDefault();
                if (cur != null)
                {
                    _selectedYear = cur;
                    OnPropertyChanged(nameof(SelectedYear));
                    ClassGrades = await _db.GetClassGradesAsync(cur.Id);
                }
            }
        }
        finally { IsBusy = false; }
    }

    private void ResetFields()
    {
        FirstName = string.Empty; LastName = string.Empty;
        DateOfBirth = DateTime.Now.AddYears(-12);
        Gender = null; BloodGroup = null; Religion = null; Category = null;
        AadharNumber = null; Phone = null; Email = null; PreviousSchool = null;
        FatherName = null; FatherPhone = null; FatherOccupation = null;
        MotherName = null; MotherPhone = null; EmergencyContact = null;
        Address = null; City = null; State = null; PinCode = null;
        _selectedGrade = null; OnPropertyChanged(nameof(SelectedGrade));
        _selectedSection = null; OnPropertyChanged(nameof(SelectedSection));
        RollNumber = null; AdmissionDate = DateTime.Now;
        IsHostelResident = false; SelectedFloor = null; SelectedRoom = null; BedNumber = null;
        Notes = null;
        MonthlyTuitionFeeText = "0";
        MonthlyHostelFeeText  = "0";
        _ = PreloadFeeDefaultsAsync();
    }

    private async Task PreloadFeeDefaultsAsync()
    {
        var year = _selectedYear ?? AcademicYears.FirstOrDefault(y => y.IsCurrent);
        if (year == null) return;
        var categories  = await _db.GetFeeCategoriesAsync(activeOnly: true);
        var structures  = await _db.GetFeeStructuresAsync(year.Id);
        var tuitionCat  = categories.FirstOrDefault(c => !c.IsHostelFee && c.IsMonthly);
        var hostelCat   = categories.FirstOrDefault(c => c.IsHostelFee  && c.IsMonthly);
        if (tuitionCat != null)
        {
            var str = structures.FirstOrDefault(s => s.FeeCategoryId == tuitionCat.Id);
            if (str != null) MonthlyTuitionFeeText = str.Amount.ToString("N0").Replace(",", "");
        }
        if (hostelCat != null)
        {
            var str = structures.FirstOrDefault(s => s.FeeCategoryId == hostelCat.Id);
            if (str != null) MonthlyHostelFeeText = str.Amount.ToString("N0").Replace(",", "");
        }
    }

    private async Task PopulateAsync(Student s)
    {
        // Step 1
        FirstName = s.FirstName; LastName = s.LastName;
        DateOfBirth = s.DateOfBirth == default ? DateTime.Now.AddYears(-12) : s.DateOfBirth;
        Gender = s.Gender; BloodGroup = s.BloodGroup; Religion = s.Religion;
        Category = s.Category; AadharNumber = s.AadharNumber;
        Phone = s.Phone; Email = s.Email; PreviousSchool = s.PreviousSchool;

        // Step 2
        FatherName = s.FatherName; FatherPhone = s.FatherPhone; FatherOccupation = s.FatherOccupation;
        MotherName = s.MotherName; MotherPhone = s.MotherPhone; EmergencyContact = s.EmergencyContact;
        Address = s.Address; City = s.City; State = s.State; PinCode = s.PinCode;

        // Step 3
        RollNumber = s.RollNumber; AdmissionDate = s.AdmissionDate;
        IsHostelResident      = s.IsHostelResident;
        Notes                 = s.Notes;
        MonthlyTuitionFeeText = s.MonthlyTuitionFee > 0 ? s.MonthlyTuitionFee.ToString("N0").Replace(",", "") : "0";
        MonthlyHostelFeeText  = s.MonthlyHostelFee  > 0 ? s.MonthlyHostelFee.ToString("N0").Replace(",", "")  : "0";

        var year = AcademicYears.FirstOrDefault(y => y.Id == s.AcademicYearId);
        if (year != null)
        {
            _selectedYear = year;
            OnPropertyChanged(nameof(SelectedYear));
            ClassGrades = await _db.GetClassGradesAsync(year.Id);

            var grade = ClassGrades.FirstOrDefault(g => g.Id == s.ClassGradeId);
            if (grade != null)
            {
                _selectedGrade = grade;
                OnPropertyChanged(nameof(SelectedGrade));
                Sections = await _db.GetSectionsAsync(grade.Id);
                _selectedSection = Sections.FirstOrDefault(sec => sec.Id == s.SectionId);
                OnPropertyChanged(nameof(SelectedSection));
            }
        }

        if (s.IsHostelResident)
        {
            var allotment = await _db.GetActiveAllotmentForStudentAsync(s.Id);
            if (allotment != null)
            {
                var allRooms = await _db.GetRoomsAsync();
                var theRoom = allRooms.FirstOrDefault(r => r.Id == allotment.RoomId);
                if (theRoom != null)
                {
                    var floorLabel = $"Floor {theRoom.Floor}";
                    var floorIdx = AvailableFloors.IndexOf(floorLabel);
                    if (floorIdx >= 0)
                    {
                        _selectedFloor = floorLabel;
                        OnPropertyChanged(nameof(SelectedFloor));
                        Rooms = await _db.GetRoomsByFloorAsync(theRoom.Floor);
                        _selectedRoom = Rooms.FirstOrDefault(r => r.Id == allotment.RoomId);
                        OnPropertyChanged(nameof(SelectedRoom));
                    }
                }
                BedNumber = allotment.BedNumber;
            }
        }
    }

    // ── Navigation ────────────────────────────────────────────────────────────

    private Task NextAsync()
    {
        StatusMessage = null;
        if (CurrentStep == 1 && !ValidateStep1()) return Task.CompletedTask;
        if (CurrentStep < 3) CurrentStep++;
        return Task.CompletedTask;
    }

    private void GoBack()
    {
        StatusMessage = null;
        if (CurrentStep > 1) CurrentStep--;
    }

    private bool ValidateStep1()
    {
        if (string.IsNullOrWhiteSpace(FirstName)) { StatusMessage = "First name is required."; return false; }
        if (string.IsNullOrWhiteSpace(LastName)) { StatusMessage = "Last name is required."; return false; }
        return true;
    }

    // ── Save ──────────────────────────────────────────────────────────────────

    private async Task SaveAsync()
    {
        StatusMessage = null;
        if (SelectedYear == null) { StatusMessage = "Please select an academic year."; return; }
        if (SelectedGrade == null) { StatusMessage = "Please select a class."; return; }

        IsBusy = true;
        try
        {
            bool isNew = _studentId == 0;
            var student = isNew
                ? new Student { CreatedAt = DateTime.Now }
                : await _db.GetStudentAsync(_studentId) ?? new Student { Id = _studentId };

            if (isNew)
                student.AdmissionNumber = await GenerateAdmissionNumberAsync();

            student.FirstName = FirstName.Trim();
            student.LastName = LastName.Trim();
            student.DateOfBirth = DateOfBirth;
            student.Gender = Gender;
            student.BloodGroup = BloodGroup;
            student.Religion = Religion?.Trim();
            student.Category = Category;
            student.AadharNumber = AadharNumber?.Trim();
            student.Phone = Phone?.Trim();
            student.Email = Email?.Trim();
            student.PreviousSchool = PreviousSchool?.Trim();
            student.FatherName = FatherName?.Trim();
            student.FatherPhone = FatherPhone?.Trim();
            student.FatherOccupation = FatherOccupation?.Trim();
            student.MotherName = MotherName?.Trim();
            student.MotherPhone = MotherPhone?.Trim();
            student.EmergencyContact = EmergencyContact?.Trim();
            student.Address = Address?.Trim();
            student.City = City?.Trim();
            student.State = State?.Trim();
            student.PinCode = PinCode?.Trim();
            student.AcademicYearId = SelectedYear.Id;
            student.ClassGradeId = SelectedGrade.Id;
            student.SectionId = SelectedSection?.Id;
            student.RollNumber = RollNumber?.Trim();
            student.AdmissionDate = AdmissionDate;
            student.IsHostelResident  = IsHostelResident;
            student.Notes             = Notes?.Trim();
            student.MonthlyTuitionFee = decimal.TryParse(MonthlyTuitionFeeText, out var tf) ? tf : 0;
            student.MonthlyHostelFee  = decimal.TryParse(MonthlyHostelFeeText,  out var hf) ? hf : 0;
            student.IsActive = true;

            await _db.SaveStudentAsync(student);

            if (isNew && IsHostelResident && SelectedRoom != null)
            {
                await _db.SaveHostelAllotmentAsync(new HostelAllotment
                {
                    StudentId = student.Id,
                    RoomId = SelectedRoom.Id,
                    BedNumber = BedNumber?.Trim(),
                    AllotmentDate = AdmissionDate,
                    IsActive = true,
                    AcademicYearId = SelectedYear.Id,
                    CreatedAt = DateTime.Now
                });
            }

            if (isNew)
                await Shell.Current.GoToAsync($"admissionslip?studentId={student.Id}");
            else
                await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            StatusMessage = $"Save failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private async Task<string> GenerateAdmissionNumberAsync()
    {
        var yearLabel = SelectedYear?.StartDate.Year.ToString() ?? DateTime.Now.Year.ToString();
        var prefix = $"STU-{yearLabel}-";
        var all = await _db.GetStudentsAsync();
        var count = all.Count(s => s.AdmissionNumber.StartsWith(prefix));
        return $"{prefix}{count + 1:D3}";
    }
}
