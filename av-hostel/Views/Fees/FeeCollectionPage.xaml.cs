using av_hostel.Services;
using av_hostel.ViewModels.Fees;

namespace av_hostel.Views.Fees;

[QueryProperty(nameof(StudentId), "studentId")]
public partial class FeeCollectionPage : ContentPage
{
    private readonly FeeCollectionViewModel _viewModel;

    public string StudentId
    {
        set => _viewModel.PresetStudentId(int.TryParse(value, out var id) ? id : 0);
    }

    public FeeCollectionPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new FeeCollectionViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
