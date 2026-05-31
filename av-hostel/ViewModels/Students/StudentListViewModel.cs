using System.Collections.ObjectModel;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Students;

public class StudentListItem
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Initials { get; set; } = string.Empty;
    public string AdmissionNumber { get; set; } = string.Empty;
    public string ClassInfo { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsHostelResident { get; set; }
    public string AvatarColor { get; set; } = "#2563EB";
}

public class StudentListViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private List<StudentListItem> _allStudents = new();

    private static readonly string[] AvatarColors =
        { "#2563EB", "#16A34A", "#D97706", "#DC2626", "#7C3AED", "#0891B2", "#DB2777", "#65A30D" };

    public StudentListViewModel(DatabaseService db)
    {
        _db = db;
        Students = new ObservableCollection<StudentListItem>();
        FilterCommand = new Command<string>(f => { SelectedFilter = f; ApplyFilters(); });
        AddCommand = new Command(async () => await Shell.Current.GoToAsync("studentadmission"));
        SelectCommand = new Command<StudentListItem>(async item =>
            await Shell.Current.GoToAsync($"studentdetail?id={item.Id}"));
    }

    public ICommand FilterCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand SelectCommand { get; }

    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set { SetProperty(ref _searchText, value); ApplyFilters(); }
    }

    private string _selectedFilter = "All";
    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            SetProperty(ref _selectedFilter, value);
            OnPropertyChanged(nameof(IsAllSelected));
            OnPropertyChanged(nameof(IsActiveSelected));
            OnPropertyChanged(nameof(IsInactiveSelected));
            OnPropertyChanged(nameof(IsHostelSelected));
            OnPropertyChanged(nameof(IsDayScholarSelected));
        }
    }

    public bool IsAllSelected => SelectedFilter == "All";
    public bool IsActiveSelected => SelectedFilter == "Active";
    public bool IsInactiveSelected => SelectedFilter == "Inactive";
    public bool IsHostelSelected => SelectedFilter == "Hostel";
    public bool IsDayScholarSelected => SelectedFilter == "Day Scholar";

    public ObservableCollection<StudentListItem> Students { get; }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { SetProperty(ref _isBusy, value); OnPropertyChanged(nameof(IsNotBusy)); }
    }
    public bool IsNotBusy => !IsBusy;

    private bool _isEmpty;
    public bool IsEmpty { get => _isEmpty; set => SetProperty(ref _isEmpty, value); }

    private string _countLabel = string.Empty;
    public string CountLabel { get => _countLabel; set => SetProperty(ref _countLabel, value); }

    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var grades = new Dictionary<int, string>();
            var year = await _db.GetCurrentAcademicYearAsync();
            if (year != null)
            {
                foreach (var g in await _db.GetClassGradesAsync(year.Id))
                    grades[g.Id] = g.Name;
            }

            var raw = await _db.GetStudentsAsync();
            _allStudents = raw.Select(s => new StudentListItem
            {
                Id = s.Id,
                FullName = $"{s.FirstName} {s.LastName}".Trim(),
                Initials = BuildInitials(s.FirstName, s.LastName),
                AdmissionNumber = s.AdmissionNumber,
                ClassInfo = BuildClassInfo(s, grades),
                IsActive = s.IsActive,
                IsHostelResident = s.IsHostelResident,
                AvatarColor = AvatarColors[Math.Abs((s.FirstName + s.LastName).GetHashCode()) % AvatarColors.Length]
            }).ToList();

            ApplyFilters();
        }
        finally { IsBusy = false; }
    }

    private void ApplyFilters()
    {
        IEnumerable<StudentListItem> result = _allStudents;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var q = SearchText.Trim().ToLowerInvariant();
            result = result.Where(s =>
                s.FullName.ToLowerInvariant().Contains(q) ||
                s.AdmissionNumber.ToLowerInvariant().Contains(q) ||
                s.ClassInfo.ToLowerInvariant().Contains(q));
        }

        result = SelectedFilter switch
        {
            "Active"      => result.Where(s => s.IsActive),
            "Inactive"    => result.Where(s => !s.IsActive),
            "Hostel"      => result.Where(s => s.IsHostelResident),
            "Day Scholar" => result.Where(s => !s.IsHostelResident),
            _             => result
        };

        Students.Clear();
        foreach (var s in result) Students.Add(s);
        int n = Students.Count;
        CountLabel = n == 1 ? "1 student" : $"{n} students";
        IsEmpty = n == 0;
    }

    private static string BuildInitials(string first, string last)
    {
        var a = first.Length > 0 ? first[0].ToString().ToUpperInvariant() : "";
        var b = last.Length > 0 ? last[0].ToString().ToUpperInvariant() : "";
        return $"{a}{b}";
    }

    private static string BuildClassInfo(Student s, Dictionary<int, string> grades)
    {
        grades.TryGetValue(s.ClassGradeId, out var cls);
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(cls)) parts.Add(cls);
        if (!string.IsNullOrEmpty(s.RollNumber)) parts.Add($"Roll {s.RollNumber}");
        return parts.Count > 0 ? string.Join("  •  ", parts) : "—";
    }
}
