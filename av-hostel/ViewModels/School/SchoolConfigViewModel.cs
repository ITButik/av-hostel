using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.School;

public class SchoolConfigViewModel : ObservableObject
{
    private readonly DatabaseService _db;
    private Models.School _school = new();
    private bool _isFirstLaunch;

    public SchoolConfigViewModel(DatabaseService db)
    {
        _db = db;
        SaveCommand = new Command(
            execute: async () => await SaveAsync(),
            canExecute: () => !IsBusy);
    }

    // ── Commands ──────────────────────────────────────────────────────────────

    public ICommand SaveCommand { get; }

    // ── School fields ─────────────────────────────────────────────────────────

    private string _name = string.Empty;
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    private string? _registrationNumber;
    public string? RegistrationNumber
    {
        get => _registrationNumber;
        set => SetProperty(ref _registrationNumber, value);
    }

    private string? _boardAffiliation;
    public string? BoardAffiliation
    {
        get => _boardAffiliation;
        set => SetProperty(ref _boardAffiliation, value);
    }

    private string? _principal;
    public string? Principal
    {
        get => _principal;
        set => SetProperty(ref _principal, value);
    }

    private string? _phone;
    public string? Phone
    {
        get => _phone;
        set => SetProperty(ref _phone, value);
    }

    private string? _email;
    public string? Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    private string? _website;
    public string? Website
    {
        get => _website;
        set => SetProperty(ref _website, value);
    }

    private string? _address;
    public string? Address
    {
        get => _address;
        set => SetProperty(ref _address, value);
    }

    private string? _city;
    public string? City
    {
        get => _city;
        set => SetProperty(ref _city, value);
    }

    private string? _state;
    public string? State
    {
        get => _state;
        set => SetProperty(ref _state, value);
    }

    private string? _pinCode;
    public string? PinCode
    {
        get => _pinCode;
        set => SetProperty(ref _pinCode, value);
    }

    // ── Academic year (read-only display) ─────────────────────────────────────

    private string _currentYearName = "—";
    public string CurrentYearName
    {
        get => _currentYearName;
        private set => SetProperty(ref _currentYearName, value);
    }

    private string _academicYearRange = "—";
    public string AcademicYearRange
    {
        get => _academicYearRange;
        private set => SetProperty(ref _academicYearRange, value);
    }

    // ── Notification preferences (stored in app Preferences) ─────────────────

    public bool FeeReminderEnabled
    {
        get => Preferences.Default.Get("pref_fee_reminder", true);
        set
        {
            Preferences.Default.Set("pref_fee_reminder", value);
            OnPropertyChanged();
        }
    }

    public bool SmsAlertsEnabled
    {
        get => Preferences.Default.Get("pref_sms_alerts", false);
        set
        {
            Preferences.Default.Set("pref_sms_alerts", value);
            OnPropertyChanged();
        }
    }

    // ── UI state ─────────────────────────────────────────────────────────────

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            SetProperty(ref _isBusy, value);
            OnPropertyChanged(nameof(IsNotBusy));
            ((Command)SaveCommand).ChangeCanExecute();
        }
    }

    public bool IsNotBusy => !IsBusy;

    private string? _statusMessage;
    public string? StatusMessage
    {
        get => _statusMessage;
        set
        {
            SetProperty(ref _statusMessage, value);
            OnPropertyChanged(nameof(HasStatusMessage));
            OnPropertyChanged(nameof(IsErrorVisible));
            OnPropertyChanged(nameof(IsSuccessVisible));
        }
    }

    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    private bool _isError;
    public bool IsError
    {
        get => _isError;
        set
        {
            SetProperty(ref _isError, value);
            OnPropertyChanged(nameof(IsSuccess));
            OnPropertyChanged(nameof(IsErrorVisible));
            OnPropertyChanged(nameof(IsSuccessVisible));
        }
    }

    public bool IsSuccess => !_isError;
    public bool IsErrorVisible => HasStatusMessage && IsError;
    public bool IsSuccessVisible => HasStatusMessage && !IsError;

    // ── Load & Save ───────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        IsBusy = true;
        try
        {
            _school        = await _db.GetSchoolAsync() ?? new Models.School();
            _isFirstLaunch = string.IsNullOrWhiteSpace(_school.Name);
            PopulateFromModel(_school);

            var year = await _db.GetCurrentAcademicYearAsync();
            if (year != null)
            {
                CurrentYearName = year.Name;
                AcademicYearRange = $"{year.StartDate:d MMM yyyy}  –  {year.EndDate:d MMM yyyy}";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void PopulateFromModel(Models.School s)
    {
        Name = s.Name;
        RegistrationNumber = s.RegistrationNumber;
        BoardAffiliation = s.BoardAffiliation;
        Principal = s.Principal;
        Phone = s.Phone;
        Email = s.Email;
        Website = s.Website;
        Address = s.Address;
        City = s.City;
        State = s.State;
        PinCode = s.PinCode;
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            ShowStatus("School name is required.", isError: true);
            return;
        }

        IsBusy = true;
        ClearStatus();
        try
        {
            _school.Name = Name.Trim();
            _school.RegistrationNumber = RegistrationNumber?.Trim();
            _school.BoardAffiliation = BoardAffiliation;
            _school.Principal = Principal?.Trim();
            _school.Phone = Phone?.Trim();
            _school.Email = Email?.Trim();
            _school.Website = Website?.Trim();
            _school.Address = Address?.Trim();
            _school.City = City?.Trim();
            _school.State = State?.Trim();
            _school.PinCode = PinCode?.Trim();

            await _db.SaveSchoolAsync(_school);

            if (_isFirstLaunch)
            {
                // First-time setup complete — go to dashboard
                _isFirstLaunch = false;
                await Shell.Current.GoToAsync("//dashboard");
            }
            else
            {
                ShowStatus("Changes saved successfully.", isError: false);
                await Task.Delay(3000);
                ClearStatus();
            }
        }
        catch (Exception ex)
        {
            ShowStatus($"Save failed: {ex.Message}", isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowStatus(string message, bool isError)
    {
        IsError = isError;
        StatusMessage = message;
    }

    private void ClearStatus()
    {
        StatusMessage = null;
        IsError = false;
    }
}
