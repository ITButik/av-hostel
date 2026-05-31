using av_hostel.Services;
using av_hostel.ViewModels.School;

namespace av_hostel.Views.School;

public partial class SchoolConfigPage : ContentPage
{
    private readonly SchoolConfigViewModel _viewModel;

    public SchoolConfigPage()
    {
        InitializeComponent();

        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new SchoolConfigViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
