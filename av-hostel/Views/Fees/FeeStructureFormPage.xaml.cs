using av_hostel.Services;
using av_hostel.ViewModels.Fees;

namespace av_hostel.Views.Fees;

[QueryProperty(nameof(StructureId), "structureId")]
public partial class FeeStructureFormPage : ContentPage
{
    private readonly FeeStructureFormViewModel _viewModel;

    public string StructureId
    {
        set => _viewModel.SetStructureId(int.TryParse(value, out var id) ? id : 0);
    }

    public FeeStructureFormPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new FeeStructureFormViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
