using Microsoft.UI.Xaml;
using Prism.Dialogs;
using Prism.Ioc;
using Prism.Modularity;

namespace NativeWinUISmoke;

public partial class App : Prism.DryIoc.PrismApplication
{
    private readonly SmokeState _state = new();

    private LaunchActivatedEventArgs? _launch;
    private int _windowCount;
    private int _activationCount;
    private int _initializationCount;

    public App()
    {
        InitializeComponent();
        UnhandledException += (_, args) => _state.Check(false, args.Exception.ToString());
    }

    protected override bool RequiresWindow(LaunchActivatedEventArgs args)
    {
        _launch ??= args;
        return base.RequiresWindow(args);
    }

    protected override Window CreateWindow()
    {
        _windowCount++;
        return new Window { Title = "Prism native WinUI smoke: primary" };
    }

    protected override void OnLaunchActivated(LaunchActivatedEventArgs args)
    {
        _activationCount++;
        _state.Check(ReferenceEquals(args, _launch) && _initializationCount == 1,
            "Launch receives the original arguments after initialization.");
    }

    protected override UIElement CreateShell() => Container.Resolve<SmokeShell>();

    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        _state.Check(Container.Resolve<Window>().Title == "Prism native WinUI smoke: primary",
            "The initial window is available during application registration.");
        containerRegistry.RegisterInstance(_state);
        containerRegistry.RegisterDialogWindow<ObservedDialogWindow>(nameof(ObservedDialogWindow));
        SmokeNavigationChecks.RegisterTypes(containerRegistry);
        SmokeAdapterChecks.RegisterTypes(containerRegistry);
        containerRegistry.RegisterForNavigation<HomeView, HomeViewModel>();
        containerRegistry.RegisterForNavigation<DefaultView, DefaultViewModel>();
        containerRegistry.RegisterForNavigation<DefaultView, DefaultViewModel>("LateDefault");
        containerRegistry.RegisterDialog<SmokeDialog, SmokeDialogViewModel>();
    }

    protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog) =>
        moduleCatalog.AddModule<SmokeModule>();

    protected override void OnInitialized()
    {
        base.OnInitialized();
        _initializationCount++;
        _state.Check(_activationCount == 0, "Launch callbacks wait for OnInitialized to return.");
        OnLaunched(_launch!);
        var window = Container.Resolve<Window>();
        var shell = (SmokeShell)window.Content;
        _state.Check(_state.ModuleInitializedCount == 1,
            "Module initialized exactly once before App.OnInitialized.");
        SmokeChecks.CheckInitialized(_state, RegionManager, shell);

        // Let OnInitialized return before starting the interactive checks.
        if (!shell.DispatcherQueue.TryEnqueue(async () =>
        {
            _state.Check(_activationCount == 2, "Both launches delivered after the shell finished loading.");
            OnLaunched(_launch!);
            _state.Check(_activationCount == 3 && _windowCount == 1 && _initializationCount == 1 &&
                ReferenceEquals(window, Container.Resolve<Window>()) && ReferenceEquals(shell, window.Content),
                "A warm launch reuses the initialized window and shell.");
            await new SmokeChecks(Container, window, _state).RunAsync();
        }))
        {
            _state.Check(false, "Unable to queue smoke checks.");
            Environment.ExitCode = 1;
        }
    }
}
