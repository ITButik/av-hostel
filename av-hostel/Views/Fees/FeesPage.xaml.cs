using av_hostel.Services;
using av_hostel.ViewModels.Fees;

namespace av_hostel.Views.Fees;

public partial class FeesPage : ContentPage
{
    private readonly FeesPageViewModel _viewModel;

    public FeesPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new FeesPageViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
