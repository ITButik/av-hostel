using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Students;

public class AdmissionSlipViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private int _studentId;

    public AdmissionSlipViewModel(DatabaseService db) => _db = db;

    public void SetStudentId(int id) => _studentId = id;

    private string _schoolName = "School";
    public string SchoolName { get => _schoolName; set => SetProperty(ref _schoolName, value); }

    private string _admissionNumber = string.Empty;
    public string AdmissionNumber { get => _admissionNumber; set => SetProperty(ref _admissionNumber, value); }

    private string _studentName = string.Empty;
    public string StudentName { get => _studentName; set => SetProperty(ref _studentName, value); }

    private string _initials = string.Empty;
    public string Initials { get => _initials; set => SetProperty(ref _initials, value); }

    private string _dateOfBirth = "—";
    public string DateOfBirth { get => _dateOfBirth; set => SetProperty(ref _dateOfBirth, value); }

    private string _gender = "—";
    public string Gender { get => _gender; set => SetProperty(ref _gender, value); }

    private string _bloodGroup = "—";
    public string BloodGroup { get => _bloodGroup; set => SetProperty(ref _bloodGroup, value); }

    private string _className = "—";
    public string ClassName { get => _className; set => SetProperty(ref _className, value); }

    private string _sectionName = "—";
    public string SectionName { get => _sectionName; set => SetProperty(ref _sectionName, value); }

    private string _rollNumber = "—";
    public string RollNumber { get => _rollNumber; set => SetProperty(ref _rollNumber, value); }

    private string _academicYear = "—";
    public string AcademicYear { get => _academicYear; set => SetProperty(ref _academicYear, value); }

    private string _fatherName = "—";
    public string FatherName { get => _fatherName; set => SetProperty(ref _fatherName, value); }

    private string _motherName = "—";
    public string MotherName { get => _motherName; set => SetProperty(ref _motherName, value); }

    private string _contactNumber = "—";
    public string ContactNumber { get => _contactNumber; set => SetProperty(ref _contactNumber, value); }

    private string _address = "—";
    public string Address { get => _address; set => SetProperty(ref _address, value); }

    private string _admissionDate = "—";
    public string AdmissionDate { get => _admissionDate; set => SetProperty(ref _admissionDate, value); }

    private bool _isHostelResident;
    public bool IsHostelResident { get => _isHostelResident; set { SetProperty(ref _isHostelResident, value); OnPropertyChanged(nameof(ShowHostelRow)); } }
    public bool ShowHostelRow => IsHostelResident;

    private string _hostelInfo = "—";
    public string HostelInfo { get => _hostelInfo; set => SetProperty(ref _hostelInfo, value); }

    private bool _isBusy;
    public bool IsBusy { get => _isBusy; set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;

    public async Task LoadAsync()
    {
        if (_studentId == 0) return;
        IsBusy = true;
        try
        {
            var student = await _db.GetStudentAsync(_studentId);
            if (student == null) return;

            var school = await _db.GetSchoolAsync();
            SchoolName = school?.Name ?? "AV Hostel";

            AdmissionNumber = student.AdmissionNumber;
            StudentName = $"{student.FirstName} {student.LastName}".Trim();
            var a = student.FirstName.Length > 0 ? student.FirstName[0].ToString().ToUpperInvariant() : "";
            var b = student.LastName.Length > 0 ? student.LastName[0].ToString().ToUpperInvariant() : "";
            Initials = $"{a}{b}";

            DateOfBirth = student.DateOfBirth != default ? student.DateOfBirth.ToString("dd MMM yyyy") : "—";
            Gender = student.Gender ?? "—";
            BloodGroup = student.BloodGroup ?? "—";

            var years = await _db.GetAcademicYearsAsync();
            AcademicYear = years.FirstOrDefault(y => y.Id == student.AcademicYearId)?.Name ?? "—";

            var grades = await _db.GetClassGradesAsync(student.AcademicYearId);
            ClassName = grades.FirstOrDefault(g => g.Id == student.ClassGradeId)?.Name ?? "—";

            if (student.SectionId.HasValue)
            {
                var sections = await _db.GetSectionsAsync(student.ClassGradeId);
                SectionName = sections.FirstOrDefault(s => s.Id == student.SectionId)?.Name ?? "—";
            }

            RollNumber = student.RollNumber ?? "—";
            FatherName = student.FatherName ?? "—";
            MotherName = student.MotherName ?? "—";
            ContactNumber = student.FatherPhone ?? student.Phone ?? "—";

            var addrParts = new[] { student.Address, student.City, student.State, student.PinCode }
                .Where(p => !string.IsNullOrWhiteSpace(p));
            Address = string.Join(", ", addrParts) is { Length: > 0 } addr ? addr : "—";

            AdmissionDate = student.AdmissionDate.ToString("dd MMM yyyy");
            IsHostelResident = student.IsHostelResident;

            if (student.IsHostelResident)
            {
                var allotment = await _db.GetActiveAllotmentForStudentAsync(student.Id);
                if (allotment != null)
                {
                    var rooms = await _db.GetRoomsAsync();
                    var room = rooms.FirstOrDefault(r => r.Id == allotment.RoomId);
                    if (room != null)
                    {
                        HostelInfo = $"Floor {room.Floor}, Room {room.RoomNumber}"
                            + (allotment.BedNumber != null ? $", Bed {allotment.BedNumber}" : "");
                    }
                }
            }
        }
        finally { IsBusy = false; }
    }
}
