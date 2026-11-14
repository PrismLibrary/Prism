namespace Playground.Module.ViewModels;

internal class DialogLabViewModel : BindableBase
{
    private readonly IDialogService _dialogService;

    public DialogLabViewModel(IDialogService dialogService)
    {
        _dialogService = dialogService;
        ShowNotificationCommand = new DelegateCommand(ShowNotification);
        ShowConfirmCommand = new DelegateCommand(ShowConfirm);
    }

    public string LastResult
    {
        get;
        set => SetProperty(ref field, value);
    } = string.Empty;

    public DelegateCommand ShowNotificationCommand { get; }

    public DelegateCommand ShowConfirmCommand { get; }

    private void ShowNotification()
    {
        _dialogService.ShowDialog(
            PlaygroundKeys.Notification,
            new DialogParameters
            {
                { "title", "Notification" },
                { "message", "Message passed through DialogParameters." }
            });
    }

    private void ShowConfirm()
    {
        _dialogService.ShowDialog(
            PlaygroundKeys.Confirm,
            new DialogParameters { { "message", "Discard unsaved playground changes?" } },
            r => LastResult = $"Confirm dialog closed: {r.Result}");
    }
}
