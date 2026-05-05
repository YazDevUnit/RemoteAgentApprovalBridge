using System.Collections.ObjectModel;
using System.Windows.Input;
using Bridge.Mobile.Models;
using Bridge.Mobile.Services;
using Bridge.Mobile.Views;

namespace Bridge.Mobile.ViewModels;

public class PendingRequestsViewModel : BaseViewModel
{
    private readonly BridgeApiService _apiService;
    private readonly SignalRService _signalR;

    public ObservableCollection<ApprovalRequestModel> Requests { get; } = new();

    private bool _isConnected;
    public bool IsConnected
    {
        get => _isConnected;
        set => SetProperty(ref _isConnected, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand OpenRequestCommand { get; }

    public PendingRequestsViewModel(BridgeApiService apiService, SignalRService signalR)
    {
        _apiService = apiService;
        _signalR = signalR;
        Title = "Pending Requests";

        RefreshCommand = new Command(async () => await LoadRequestsAsync());
        OpenRequestCommand = new Command<ApprovalRequestModel>(async r => await OpenRequestAsync(r));

        _signalR.RequestCreated += OnRequestCreated;
        _signalR.RequestUpdated += OnRequestUpdated;
        _signalR.ConnectionStatusChanged += connected =>
        {
            IsConnected = connected;
        };

        IsConnected = _signalR.IsConnected;
    }

    public async Task LoadRequestsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var requests = await _apiService.GetPendingRequestsAsync();
            Requests.Clear();
            foreach (var r in requests)
                Requests.Add(r);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", ex.Message, "OK");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void OnRequestCreated(ApprovalRequestModel request)
    {
        Requests.Insert(0, request);
    }

    private void OnRequestUpdated(ApprovalRequestModel request)
    {
        var existing = Requests.FirstOrDefault(r => r.Id == request.Id);
        if (existing != null)
        {
            var index = Requests.IndexOf(existing);
            Requests[index] = request;
        }
    }

    private async Task OpenRequestAsync(ApprovalRequestModel request)
    {
        await Shell.Current.GoToAsync($"{nameof(RequestDetailPage)}",
            new Dictionary<string, object> { { "Request", request } });
    }
}
