using Bridge.Mobile.ViewModels;

namespace Bridge.Mobile.Views;

public partial class RequestDetailPage : ContentPage
{
    public RequestDetailPage(RequestDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
