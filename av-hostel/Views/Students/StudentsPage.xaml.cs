using av_hostel.Services;
using av_hostel.ViewModels.Students;

namespace av_hostel.Views.Students;

public partial class StudentsPage : ContentPage
{
    private readonly StudentListViewModel _viewModel;

    public StudentsPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new StudentListViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
