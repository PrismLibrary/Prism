using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Prism.Dialogs;
using Prism.Ioc;
using Prism.Navigation.Regions;

namespace NativeWinUISmoke;

public sealed partial class SmokeShell : Grid
{
    public const string RegionName = "SmokeContent";
    public const string NestedRegionName = "NestedSmokeContent";

    public SmokeShell(SmokeState state, IDialogService dialogService,
        IContainerProvider container)
    {
        DialogService = dialogService;
        Container = container;
        InitializeComponent();
        Log.ItemsSource = state.Messages;
        DialogButton.Click += (_, _) =>
        {
            DialogButton.IsEnabled = false;
            var callback = new DialogCallback()
                .OnClose(result =>
                {
                    state.Write($"Manual dialog closed: {result.Result}.");
                    DialogButton.IsEnabled = true;
                })
                .OnError((Exception exception) =>
                {
                    state.Check(false, exception.ToString());
                    DialogButton.IsEnabled = true;
                });
            dialogService.ShowDialog(nameof(SmokeDialog), new DialogParameters(), callback);
        };

    }

    public ContentControl RegionHost => RegionControl;
    public IDialogService DialogService { get; }
    public IContainerProvider Container { get; }

    public void EnableManualChecks() => DialogButton.IsEnabled = true;
}
