using Bridge.Mobile.ViewModels;

namespace Bridge.Mobile.Views;

public partial class PendingRequestsPage : ContentPage
{
    private readonly PendingRequestsViewModel _viewModel;

    public PendingRequestsPage(PendingRequestsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadRequestsAsync();
    }
}
