using av_hostel.Services;
using av_hostel.ViewModels.Students;

namespace av_hostel.Views.Students;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class AdmissionSlipPage : ContentPage
{
    private readonly AdmissionSlipViewModel _viewModel;

    public string StudentId
    {
        set => _viewModel.SetStudentId(int.TryParse(value, out var id) ? id : 0);
    }

    public AdmissionSlipPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new AdmissionSlipViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }

    private async void OnDoneClicked(object sender, EventArgs e)
    {
        // Pop back to students list (clear the admission wizard + slip from the stack)
        await Shell.Current.GoToAsync("//students");
    }
}
