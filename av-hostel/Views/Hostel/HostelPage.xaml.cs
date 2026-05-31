using av_hostel.Services;
using av_hostel.ViewModels.Hostel;

namespace av_hostel.Views.Hostel;

public partial class HostelPage : ContentPage
{
    private readonly HostelPageViewModel _viewModel;

    public HostelPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new HostelPageViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
