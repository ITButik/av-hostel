using av_hostel.Services;
using av_hostel.ViewModels.Fees;

namespace av_hostel.Views.Fees;

[QueryProperty(nameof(TransactionId), "transactionId")]
public partial class FeeReceiptPage : ContentPage
{
    private readonly FeeReceiptViewModel _viewModel;

    public string TransactionId
    {
        set => _viewModel.SetTransactionId(int.TryParse(value, out var id) ? id : 0);
    }

    public FeeReceiptPage()
    {
        InitializeComponent();
        var db = IPlatformApplication.Current!.Services.GetRequiredService<DatabaseService>();
        _viewModel = new FeeReceiptViewModel(db);
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}
