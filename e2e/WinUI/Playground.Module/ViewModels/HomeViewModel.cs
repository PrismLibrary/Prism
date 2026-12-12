namespace Playground.Module.ViewModels;

internal class HomeViewModel : BindableBase
{
    private readonly IRegionManager _regionManager;

    public HomeViewModel(IRegionManager regionManager)
    {
        _regionManager = regionManager;
        GoToRegionLabCommand = new DelegateCommand(() =>
            _regionManager.RequestNavigate("ContentRegion", PlaygroundKeys.Regions));
        GoToDialogLabCommand = new DelegateCommand(() =>
            _regionManager.RequestNavigate("ContentRegion", PlaygroundKeys.Dialogs));
        GoToModuleCommand = new DelegateCommand(() =>
            _regionManager.RequestNavigate("ContentRegion", PlaygroundKeys.Modules));
    }

    public DelegateCommand GoToRegionLabCommand { get; }

    public DelegateCommand GoToDialogLabCommand { get; }

    public DelegateCommand GoToModuleCommand { get; }
}
