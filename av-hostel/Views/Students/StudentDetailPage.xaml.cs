using av_hostel.Services;
using av_hostel.ViewModels.Students;

namespace av_hostel.Views.Students;

[QueryProperty(nameof(StudentId), "id")]
public partial class StudentDetailPage : ContentPage
{
    private readonly StudentDetailViewModel _viewModel;

    public string StudentId
    {
        set => _viewModel.SetStudentId(int.TryParse(value, out var id) ? id : 0);
    }

    public StudentDetailPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new StudentDetailViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
