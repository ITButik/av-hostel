using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Fees;

public class FeeStructureFormViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private int _structureId;

    public FeeStructureFormViewModel(DatabaseService db)
    {
        _db = db;
        _academicYears = new List<AcademicYear>();
        _feeCategories = new List<FeeCategory>();
        _classGrades = new List<ClassGrade>();
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy && !IsLocked);
    }

    public void SetStructureId(int id) => _structureId = id;

    public ICommand SaveCommand { get; }

    // ── Picker sources ────────────────────────────────────────────────────────

    private List<AcademicYear> _academicYears;
    public List<AcademicYear> AcademicYears { get => _academicYears; set => SetProperty(ref _academicYears, value); }

    private List<FeeCategory> _feeCategories;
    public List<FeeCategory> FeeCategories { get => _feeCategories; set => SetProperty(ref _feeCategories, value); }

    private List<ClassGrade> _classGrades;
    public List<ClassGrade> ClassGrades { get => _classGrades; set => SetProperty(ref _classGrades, value); }

    private List<string> _classOptions = new() { "All Classes" };
    public List<string> ClassOptions { get => _classOptions; set => SetProperty(ref _classOptions, value); }

    // ── Form fields ───────────────────────────────────────────────────────────

    private AcademicYear? _selectedYear;
    public AcademicYear? SelectedYear
    {
        get => _selectedYear;
        set
        {
            if (SetProperty(ref _selectedYear, value) && value != null)
                ReloadClasses(value.Id);
        }
    }

    private FeeCategory? _selectedCategory;
    public FeeCategory? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
                OnPropertyChanged(nameof(IsMonthlyCategory));
        }
    }
    public bool IsMonthlyCategory => _selectedCategory?.IsMonthly ?? false;

    private string _selectedClassOption = "All Classes";
    public string SelectedClassOption { get => _selectedClassOption; set => SetProperty(ref _selectedClassOption, value); }

    private string _amountText = string.Empty;
    public string AmountText { get => _amountText; set => SetProperty(ref _amountText, value); }

    private string _dueDayText = "10";
    public string DueDayText { get => _dueDayText; set => SetProperty(ref _dueDayText, value); }

    private bool _isActive = true;
    public bool IsActive { get => _isActive; set => SetProperty(ref _isActive, value); }

    // ── State ─────────────────────────────────────────────────────────────────

    private bool _isLocked;
    public bool IsLocked
    {
        get => _isLocked;
        set
        {
            SetProperty(ref _isLocked, value);
            OnPropertyChanged(nameof(IsEditable));
            ((Command)SaveCommand).ChangeCanExecute();
        }
    }
    public bool IsEditable => !IsLocked;

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set { SetProperty(ref _isBusy, value); ((Command)SaveCommand).ChangeCanExecute(); }
    }

    private string? _statusMessage;
    public string? StatusMessage { get => _statusMessage; set { SetProperty(ref _statusMessage, value); OnPropertyChanged(nameof(HasStatus)); } }
    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    private bool _isSuccess;
    public bool IsSuccess { get => _isSuccess; set => SetProperty(ref _isSuccess, value); }

    private string _pageTitle = "Add Fee Structure";
    public string PageTitle { get => _pageTitle; set => SetProperty(ref _pageTitle, value); }

    // ── Init ──────────────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        IsBusy = true;
        StatusMessage = null;
        try
        {
            AcademicYears = await _db.GetAcademicYearsAsync();
            FeeCategories = await _db.GetFeeCategoriesAsync(activeOnly: true);

            if (_structureId > 0)
            {
                PageTitle = "Edit Fee Structure";
                var s = await _db.GetFeeStructureAsync(_structureId);
                if (s != null) await PopulateAsync(s);
            }
            else
            {
                var cur = AcademicYears.FirstOrDefault(y => y.IsCurrent) ?? AcademicYears.FirstOrDefault();
                if (cur != null)
                {
                    _selectedYear = cur;
                    OnPropertyChanged(nameof(SelectedYear));
                    await LoadClassesAsync(cur.Id);
                }
            }
        }
        finally { IsBusy = false; }
    }

    private async void ReloadClasses(int yearId)
    {
        await LoadClassesAsync(yearId);
        SelectedClassOption = "All Classes";
    }

    private async Task LoadClassesAsync(int yearId)
    {
        ClassGrades = await _db.GetClassGradesAsync(yearId);
        var opts = new List<string> { "All Classes" };
        opts.AddRange(ClassGrades.Select(g => g.Name));
        ClassOptions = opts;
    }

    private async Task PopulateAsync(FeeStructure s)
    {
        var year = AcademicYears.FirstOrDefault(y => y.Id == s.AcademicYearId);
        if (year != null)
        {
            _selectedYear = year;
            OnPropertyChanged(nameof(SelectedYear));
            await LoadClassesAsync(year.Id);
        }

        _selectedCategory = FeeCategories.FirstOrDefault(c => c.Id == s.FeeCategoryId);
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(IsMonthlyCategory));

        if (s.ClassGradeId.HasValue)
        {
            var grade = ClassGrades.FirstOrDefault(g => g.Id == s.ClassGradeId);
            SelectedClassOption = grade?.Name ?? "All Classes";
        }
        else
        {
            SelectedClassOption = "All Classes";
        }

        AmountText = s.Amount.ToString("N2");
        DueDayText = s.DueDayOfMonth.ToString();
        IsActive = s.IsActive;

        // Determine lock state
        IsLocked = s.IsLocked ||
                   await _db.HasPaidTransactionsForCategoryAsync(s.FeeCategoryId, s.AcademicYearId);
    }

    // ── Save ──────────────────────────────────────────────────────────────────

    private async Task SaveAsync()
    {
        if (SelectedYear == null) { StatusMessage = "Please select an academic year."; return; }
        if (SelectedCategory == null) { StatusMessage = "Please select a fee category."; return; }
        if (!decimal.TryParse(AmountText, out var amount) || amount <= 0)
        {
            StatusMessage = "Please enter a valid amount.";
            return;
        }

        IsBusy = true;
        StatusMessage = null;
        try
        {
            var structure = _structureId > 0
                ? await _db.GetFeeStructureAsync(_structureId) ?? new FeeStructure()
                : new FeeStructure { CreatedAt = DateTime.Now };

            structure.AcademicYearId = SelectedYear.Id;
            structure.FeeCategoryId = SelectedCategory.Id;
            structure.Amount = amount;
            structure.IsActive = IsActive;

            if (int.TryParse(DueDayText, out var day) && day is >= 1 and <= 31)
                structure.DueDayOfMonth = day;
            else
                structure.DueDayOfMonth = 10;

            // Resolve class
            var grade = ClassGrades.FirstOrDefault(g => g.Name == SelectedClassOption);
            structure.ClassGradeId = grade?.Id;

            await _db.SaveFeeStructureAsync(structure);

            IsSuccess = true;
            StatusMessage = "Fee structure saved.";
            await Task.Delay(1500);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            IsSuccess = false;
            StatusMessage = $"Save failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }
}
