using Playground.Module.Dialogs;
using Playground.Module.ViewModels;
using Playground.Module.Views;

namespace Playground.Module;

public class PlaygroundModule : IModule
{
    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<HomeView, HomeViewModel>(PlaygroundKeys.Home);
        containerRegistry.RegisterForNavigation<RegionLabView, RegionLabViewModel>(PlaygroundKeys.Regions);
        containerRegistry.RegisterForNavigation<DialogLabView, DialogLabViewModel>(PlaygroundKeys.Dialogs);
        containerRegistry.RegisterForNavigation<ModuleAboutView, ModuleAboutViewModel>(PlaygroundKeys.Modules);
        containerRegistry.RegisterForNavigation<RegionDetailAlphaView, RegionDetailAlphaViewModel>(PlaygroundKeys.DetailAlpha);
        containerRegistry.RegisterForNavigation<RegionDetailBetaView, RegionDetailBetaViewModel>(PlaygroundKeys.DetailBeta);

        containerRegistry.RegisterDialog<NotificationDialog, NotificationDialogViewModel>(PlaygroundKeys.Notification);
        containerRegistry.RegisterDialog<ConfirmDialog, ConfirmDialogViewModel>(PlaygroundKeys.Confirm);
    }

    public void OnInitialized(IContainerProvider containerProvider)
    {
        // Initial navigation is configured by the application.
    }
}
