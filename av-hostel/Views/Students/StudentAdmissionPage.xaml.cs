using av_hostel.Services;
using av_hostel.ViewModels.Students;

namespace av_hostel.Views.Students;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class StudentAdmissionPage : ContentPage
{
    private readonly StudentAdmissionViewModel _viewModel;

    public string StudentId
    {
        set => _viewModel.SetStudentId(int.TryParse(value, out var id) ? id : 0);
    }

    public StudentAdmissionPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new StudentAdmissionViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
