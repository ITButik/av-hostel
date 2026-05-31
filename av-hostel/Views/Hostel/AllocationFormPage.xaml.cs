using av_hostel.Services;
using av_hostel.ViewModels.Hostel;

namespace av_hostel.Views.Hostel;

[QueryProperty(nameof(StudentId),    "studentId")]
[QueryProperty(nameof(AllocationId), "allocationId")]
public partial class AllocationFormPage : ContentPage
{
    private readonly AllocationFormViewModel _viewModel;

    public string StudentId
    {
        set => _viewModel.SetPresetStudentId(int.TryParse(value, out var id) ? id : 0);
    }

    public string AllocationId
    {
        set => _viewModel.SetAllotmentId(int.TryParse(value, out var id) ? id : 0);
    }

    public AllocationFormPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new AllocationFormViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
