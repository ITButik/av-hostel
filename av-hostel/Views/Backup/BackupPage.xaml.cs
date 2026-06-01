using av_hostel.ViewModels.Backup;

namespace av_hostel.Views.Backup;

public partial class BackupPage : ContentPage
{
    private readonly BackupRestoreViewModel _vm;

    public BackupPage()
    {
        InitializeComponent();
        _vm = new BackupRestoreViewModel();
        BindingContext = _vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }
}
