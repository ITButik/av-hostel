using av_hostel.ViewModels.Reports;

namespace av_hostel.Views.Reports;

public partial class ReportsPage : ContentPage
{
    private readonly ReportsPageViewModel _vm;

    public ReportsPage()
    {
        InitializeComponent();
        _vm = new ReportsPageViewModel();
        BindingContext = _vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }
}
