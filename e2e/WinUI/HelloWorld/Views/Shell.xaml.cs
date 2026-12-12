namespace HelloWorld.Views;

public sealed partial class Shell : Page
{
    private readonly IRegionManager _regionManager;

    public Shell(IRegionManager regionManager)
    {
        _regionManager = regionManager;
        InitializeComponent();
    }

    internal void TrackNavigation()
    {
        var navigationService = _regionManager.Regions["ContentRegion"].NavigationService;
        navigationService.Navigated += OnNavigated;
        MainNavigation.IsBackEnabled = navigationService.Journal.CanGoBack;
    }

    private void OnNavigated(object? sender, RegionNavigationEventArgs e)
    {
        MainNavigation.IsBackEnabled = _regionManager.Regions["ContentRegion"].NavigationService.Journal.CanGoBack;
    }
}
