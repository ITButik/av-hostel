using System.Collections.ObjectModel;
using System.Windows.Input;
using av_hostel.Models;
using av_hostel.Services;

namespace av_hostel.ViewModels.Backup;

public class AuditLogDisplayItem
{
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string TimeDisplay { get; set; } = string.Empty;
    public bool IsExport { get; set; }
}

public class BackupRestoreViewModel : ObservableObject
{
    private readonly DatabaseService _db;

    public BackupRestoreViewModel()
    {
        _db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        ActivityLog = new ObservableCollection<AuditLogDisplayItem>();
        ExportCommand = new Command(async () => await ExportAsync(), () => !IsBusy);
        ImportCommand = new Command(async () => await ImportAsync(), () => !IsBusy);
    }

    public ICommand ExportCommand { get; }
    public ICommand ImportCommand { get; }

    public ObservableCollection<AuditLogDisplayItem> ActivityLog { get; }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            SetProperty(ref _isBusy, value);
            OnPropertyChanged(nameof(IsNotBusy));
            ((Command)ExportCommand).ChangeCanExecute();
            ((Command)ImportCommand).ChangeCanExecute();
        }
    }

    public bool IsNotBusy => !_isBusy;

    private string _statusMessage = "";
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    private bool _isSuccess;
    public bool IsSuccess { get => _isSuccess; set => SetProperty(ref _isSuccess, value); }

    private bool _isStatusVisible;
    public bool IsStatusVisible { get => _isStatusVisible; set => SetProperty(ref _isStatusVisible, value); }

    private string _dbSizeDisplay = "—";
    public string DbSizeDisplay { get => _dbSizeDisplay; set => SetProperty(ref _dbSizeDisplay, value); }

    private string _lastExportDisplay = "Never";
    public string LastExportDisplay { get => _lastExportDisplay; set => SetProperty(ref _lastExportDisplay, value); }

    private bool _hasActivity;
    public bool HasActivity { get => _hasActivity; set => SetProperty(ref _hasActivity, value); }

    // ── Load ──────────────────────────────────────────────────────────────────

    public async Task LoadAsync()
    {
        var sizeBytes = await DatabaseService.GetDbFileSizeAsync();
        DbSizeDisplay = FormatBytes(sizeBytes);

        var logs = await _db.GetRecentAuditLogsAsync(8);

        var lastExport = logs.FirstOrDefault(l => l.Action == "DBExport");
        LastExportDisplay = lastExport is not null
            ? FormatTimestamp(lastExport.Timestamp)
            : "Never";

        ActivityLog.Clear();
        foreach (var log in logs)
        {
            ActivityLog.Add(new AuditLogDisplayItem
            {
                Action      = log.Action == "DBExport" ? "Exported" : "Imported",
                Details     = log.Details,
                TimeDisplay = FormatTimestamp(log.Timestamp),
                IsExport    = log.Action == "DBExport"
            });
        }
        HasActivity = ActivityLog.Count > 0;
    }

    // ── Export ────────────────────────────────────────────────────────────────

    private async Task ExportAsync()
    {
        IsBusy = true;
        HideStatus();
        try
        {
            var exportName = $"avhostel_backup_{DateTime.Now:yyyyMMdd_HHmmss}.db";
            var exportPath = Path.Combine(FileSystem.CacheDirectory, exportName);

            File.Copy(DatabaseService.DbFilePath, exportPath, overwrite: true);

            await _db.WriteAuditLogAsync("DBExport", exportName);

            await Share.RequestAsync(new ShareFileRequest
            {
                Title = "AV Hostel — Database Backup",
                File  = new ShareFile(exportPath)
            });

            ShowStatus($"Backup ready: {exportName}", success: true);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ShowStatus($"Export failed: {ex.Message}", success: false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ── Import ────────────────────────────────────────────────────────────────

    private async Task ImportAsync()
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Import Backup",
            "This will REPLACE ALL current data with the selected backup file. " +
            "This action cannot be undone. Make sure you selected the correct file.",
            "Import", "Cancel");
        if (!confirmed) return;

        FileResult? picked;
        try
        {
            picked = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = "Select AV Hostel backup (.db)",
                FileTypes   = new FilePickerFileType(
                    new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        {
                            DevicePlatform.Android,
                            new[] { "application/octet-stream", "application/x-sqlite3", "*/*" }
                        }
                    })
            });
        }
        catch (Exception ex)
        {
            ShowStatus($"Could not open file picker: {ex.Message}", success: false);
            return;
        }

        if (picked is null) return;

        IsBusy = true;
        ShowStatus("Validating backup file…", success: true);

        var tempPath = Path.Combine(
            FileSystem.CacheDirectory, $"import_temp_{Guid.NewGuid():N}.db");

        try
        {
            // Copy to local temp (handles content:// URIs on Android)
            using (var src = await picked.OpenReadAsync())
            using (var dst = File.Create(tempPath))
                await src.CopyToAsync(dst);

            // Validate
            var (valid, error) = await _db.ValidateImportAsync(tempPath);
            if (!valid)
            {
                ShowStatus(error, success: false);
                return;
            }

            ShowStatus("Replacing database…", success: true);

            // Replace DB: close → overwrite → re-init
            await _db.CloseAndResetAsync();
            File.Copy(tempPath, DatabaseService.DbFilePath, overwrite: true);
            await _db.InitializeAsync();

            await _db.WriteAuditLogAsync("DBImport", picked.FileName);
            ShowStatus("Backup imported successfully. All data has been restored.", success: true);
            await LoadAsync();
        }
        catch (Exception ex)
        {
            ShowStatus($"Import failed: {ex.Message}", success: false);
        }
        finally
        {
            // Always ensure DB is open, even if something went wrong mid-import
            await _db.InitializeAsync();
            if (File.Exists(tempPath)) File.Delete(tempPath);
            IsBusy = false;
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ShowStatus(string message, bool success)
    {
        StatusMessage  = message;
        IsSuccess      = success;
        IsStatusVisible = true;
    }

    private void HideStatus() => IsStatusVisible = false;

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1_048_576) return $"{bytes / 1_048_576.0:F1} MB";
        if (bytes >= 1_024)     return $"{bytes / 1_024.0:F0} KB";
        return $"{bytes} B";
    }

    private static string FormatTimestamp(DateTime dt)
    {
        var diff = DateTime.Now - dt;
        if (diff.TotalMinutes < 1)  return "Just now";
        if (diff.TotalHours   < 1)  return $"{(int)diff.TotalMinutes}m ago";
        if (diff.TotalHours   < 24) return $"{(int)diff.TotalHours}h ago";
        if (diff.TotalDays    < 2)  return $"Yesterday {dt:HH:mm}";
        return dt.ToString("dd MMM yyyy, HH:mm");
    }
}
