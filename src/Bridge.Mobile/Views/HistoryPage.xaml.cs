using System.Collections.ObjectModel;
using System.Windows.Input;
using Bridge.Mobile.Models;
using Bridge.Mobile.Services;

namespace Bridge.Mobile.Views;

public partial class HistoryPage : ContentPage
{
    private readonly BridgeApiService _apiService;
    public ObservableCollection<ApprovalRequestModel> Requests { get; } = new();
    public bool IsBusy { get; set; }
    public ICommand RefreshCommand { get; }

    public HistoryPage(BridgeApiService apiService)
    {
        InitializeComponent();
        _apiService = apiService;
        RefreshCommand = new Command(async () => await LoadAsync());
        BindingContext = this;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        IsBusy = true;
        OnPropertyChanged(nameof(IsBusy));
        try
        {
            var history = await _apiService.GetHistoryAsync();
            Requests.Clear();
            foreach (var r in history)
                Requests.Add(r);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(IsBusy));
        }
    }
}
