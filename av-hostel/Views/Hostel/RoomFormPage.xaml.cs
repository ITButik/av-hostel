using av_hostel.Services;
using av_hostel.ViewModels.Hostel;

namespace av_hostel.Views.Hostel;

[QueryProperty(nameof(RoomId), "roomId")]
public partial class RoomFormPage : ContentPage
{
    private readonly RoomFormViewModel _viewModel;

    public string RoomId
    {
        set => _viewModel.SetRoomId(int.TryParse(value, out var id) ? id : 0);
    }

    public RoomFormPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new RoomFormViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeAsync();
    }
}
