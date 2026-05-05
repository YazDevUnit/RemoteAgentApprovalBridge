using System.Windows.Input;
using Bridge.Mobile.Models;
using Bridge.Mobile.Services;

namespace Bridge.Mobile.ViewModels;

[QueryProperty(nameof(Request), "Request")]
public class RequestDetailViewModel : BaseViewModel
{
    private readonly BridgeApiService _apiService;

    private ApprovalRequestModel _request = new();
    public ApprovalRequestModel Request
    {
        get => _request;
        set
        {
            SetProperty(ref _request, value);
            OnPropertyChanged(nameof(ShowOptions));
            OnPropertyChanged(nameof(ShowFreeText));
            _ = MarkSeenAsync();
        }
    }

    private string _additionalText = string.Empty;
    public string AdditionalText
    {
        get => _additionalText;
        set => SetProperty(ref _additionalText, value);
    }

    private string _selectedOption = string.Empty;
    public string SelectedOption
    {
        get => _selectedOption;
        set => SetProperty(ref _selectedOption, value);
    }

    public bool ShowOptions => Request.Options?.Any() == true;
    public bool ShowFreeText => Request.RequestType is "FreeText" or "Approval";

    public ICommand AnswerCommand { get; }
    public ICommand QuickApproveCommand { get; }
    public ICommand QuickDenyCommand { get; }

    public RequestDetailViewModel(BridgeApiService apiService)
    {
        _apiService = apiService;
        Title = "Request Detail";

        AnswerCommand = new Command<string>(async option => await AnswerAsync(option));
        QuickApproveCommand = new Command(async () => await AnswerAsync("approve"));
        QuickDenyCommand = new Command(async () => await AnswerAsync("deny"));
    }

    private async Task MarkSeenAsync()
    {
        try
        {
            await _apiService.MarkSeenAsync(Request.Id);
        }
        catch { /* Best effort */ }
    }

    private async Task AnswerAsync(string option)
    {
        if (IsBusy) return;
        IsBusy = true;

        try
        {
            var answer = new AnswerModel
            {
                SelectedOption = option,
                AnswerText = string.IsNullOrWhiteSpace(AdditionalText) ? null : AdditionalText,
                ExtraInstruction = string.IsNullOrWhiteSpace(AdditionalText) ? null : AdditionalText
            };

            await _apiService.AnswerRequestAsync(Request.Id, answer);
            await Shell.Current.DisplayAlert("Done", $"Answered: {option}", "OK");
            await Shell.Current.GoToAsync("..");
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
}
