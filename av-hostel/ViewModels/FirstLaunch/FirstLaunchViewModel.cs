using System.Windows.Input;
using av_hostel.Services;

namespace av_hostel.ViewModels.FirstLaunch;

public class FirstLaunchViewModel : ObservableObject
{
    private readonly DatabaseService _db;

    public FirstLaunchViewModel()
    {
        _db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();

        StartFreshCommand   = new Command(async () =>
            await Shell.Current.GoToAsync("//schoolconfig"));
        ImportBackupCommand = new Command(async () =>
            await ImportAsync(), () => !IsBusy);
    }

    public ICommand StartFreshCommand   { get; }
    public ICommand ImportBackupCommand { get; }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            SetProperty(ref _isBusy, value);
            OnPropertyChanged(nameof(IsNotBusy));
            ((Command)ImportBackupCommand).ChangeCanExecute();
        }
    }
    public bool IsNotBusy => !_isBusy;

    private string? _statusMessage;
    public string? StatusMessage
    { get => _statusMessage; set { SetProperty(ref _statusMessage, value); OnPropertyChanged(nameof(HasStatus)); } }
    public bool HasStatus => !string.IsNullOrEmpty(_statusMessage);

    private bool _isError;
    public bool IsError { get => _isError; set => SetProperty(ref _isError, value); }

    private async Task ImportAsync()
    {
        FileResult? picked;
        try
        {
            picked = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Select AV Hostel backup (.db)",
                FileTypes   = new FilePickerFileType(
                    new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        { DevicePlatform.Android,
                          new[] { "application/octet-stream", "application/x-sqlite3", "*/*" } }
                    })
            });
        }
        catch (Exception ex)
        {
            Show($"Could not open file picker: {ex.Message}", error: true);
            return;
        }

        if (picked is null) return;

        IsBusy = true;
        Show("Validating backup file…", error: false);

        var tempPath = Path.Combine(
            FileSystem.CacheDirectory, $"import_{Guid.NewGuid():N}.db");
        try
        {
            using (var src = await picked.OpenReadAsync())
            using (var dst = File.Create(tempPath))
                await src.CopyToAsync(dst);

            var (valid, error) = await _db.ValidateImportAsync(tempPath);
            if (!valid)
            {
                Show(error, error: true);
                return;
            }

            Show("Restoring data…", error: false);
            await _db.CloseAndResetAsync();
            File.Copy(tempPath, DatabaseService.DbFilePath, overwrite: true);
            await _db.InitializeAsync();

            await Shell.Current.GoToAsync("//dashboard");
        }
        catch (Exception ex)
        {
            await _db.InitializeAsync();
            Show($"Import failed: {ex.Message}", error: true);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
            IsBusy = false;
        }
    }

    private void Show(string msg, bool error)
    {
        IsError       = error;
        StatusMessage = msg;
    }
}
