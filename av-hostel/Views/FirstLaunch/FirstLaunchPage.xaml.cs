using av_hostel.ViewModels.FirstLaunch;

namespace av_hostel.Views.FirstLaunch;

public partial class FirstLaunchPage : ContentPage
{
    public FirstLaunchPage()
    {
        InitializeComponent();
        BindingContext = new FirstLaunchViewModel();
    }

    // Prevent Android back button from returning to the empty dashboard
    protected override bool OnBackButtonPressed() => true;
}
