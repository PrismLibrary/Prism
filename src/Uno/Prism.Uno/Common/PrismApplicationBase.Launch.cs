#nullable enable
using Prism.Common;
using Prism.Modularity;
using Prism.Navigation.Regions;
#if !UNO_WINUI
using Microsoft.UI.Dispatching;
using Prism.Events;
using Prism.Properties;
#endif

namespace Prism;

public abstract partial class PrismApplicationBase
{
    private readonly Queue<LaunchActivatedEventArgs> _pendingLaunches = new();
    private Queue<LaunchActivatedEventArgs>? _startupLaunches;
    private Window? _window;
    private bool _servicesRegistered;
    private bool _windowServicesConfigured;
    private bool _openingWindow;
    private bool _initialized;

    /// <summary>Returns whether this launch should create or activate the application window. Defaults to true.</summary>
    /// <remarks>
    /// Called before service registration on the first launch. If the first launch is windowless, registration hooks must work without a window.
    /// Rich activation data is available separately through AppInstance.
    /// </remarks>
    protected virtual bool RequiresWindow(LaunchActivatedEventArgs args) => true;

    /// <summary>Handles each launch with its original arguments.</summary>
    /// <remarks>
    /// Windowless launches run after service registration. When a shell is provided, window launches wait
    /// for it to load and for <see cref="OnInitialized"/> to finish. If the window closes during startup, pending launches wait for the next window.
    /// </remarks>
    protected virtual void OnLaunchActivated(LaunchActivatedEventArgs args) { }

    /// <inheritdoc/>
    protected sealed override void OnLaunched(LaunchActivatedEventArgs args)
    {
        base.OnLaunched(args);

        // Registration hooks can reenter OnLaunched before the container is ready.
        if (_startupLaunches is not null)
        {
            _startupLaunches.Enqueue(args);
            return;
        }

        if (_servicesRegistered)
        {
            HandleLaunch(args);
            return;
        }

        _startupLaunches = new();
        try
        {
#if !UNO_WINUI
            var dispatcher = DispatcherQueue.GetForCurrentThread() ??
                throw new InvalidOperationException(NativeResources.InitializationRequiresDispatcherThread);
            if (SynchronizationContext.Current is null)
                SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(dispatcher));
#endif
            ConfigureViewModelLocator();
            HandleLaunch(args);
            while (_startupLaunches.TryDequeue(out var launch))
                HandleLaunch(launch);
        }
        finally
        {
            _startupLaunches = null;
        }
    }

    private void HandleLaunch(LaunchActivatedEventArgs args)
    {
        if (!RequiresWindow(args))
        {
            RegisterServices();
            OnLaunchActivated(args);
            return;
        }

        _pendingLaunches.Enqueue(args);
        if (_openingWindow)
            return;

        _openingWindow = true;
        if (_window is null)
        {
#if UNO_WINUI
            InitializeWindow(args);
#else
            Initialize();
#endif
        }
        else
        {
            var window = _window;
            window.Activate();
            DispatchLaunches(window);
        }
    }

    private void DispatchLaunches(Window window)
    {
        try
        {
            while (_window == window && _pendingLaunches.TryDequeue(out var args))
                OnLaunchActivated(args);
        }
        finally
        {
            if (_window == window)
                _openingWindow = false;
        }
    }

    private void RegisterServices()
    {
        if (_servicesRegistered)
            return;

        RegisterRequiredTypes(_containerExtension);
        RegisterTypes(_containerExtension);
#if !UNO_WINUI
        // Capture the UI synchronization context before any background work.
        _ = Container.Resolve<IEventAggregator>();
#endif
        RegisterFrameworkExceptionTypes();
        _servicesRegistered = true;
    }

    private void InitializeShell(Window window)
    {
        _window = window;
        if (!_windowServicesConfigured)
        {
            // Resolve the current window without retaining closed instances in the container.
            _containerExtension.Register<Window>(() => _window ?? throw new InvalidOperationException("The application window is closed."));
            RegisterServices();
            ConfigureModuleCatalog(Container.Resolve<IModuleCatalog>());
            ConfigureRegionAdapterMappings(Container.Resolve<RegionAdapterMappings>());
            ConfigureDefaultRegionBehaviors(Container.Resolve<IRegionBehaviorFactory>());
            _windowServicesConfigured = true;
        }

        var closed = false;
        var shell = CreateShell();
        var element = shell as FrameworkElement;
        window.Closed += OnClosed;

        if (shell is null)
        {
            DispatchLaunches(window);
            return;
        }

        MvvmHelpers.AutowireViewModel(shell);
        window.Content = shell;
        if (!closed)
            window.Activate();
        if (closed)
            return;

        if (element is null || element.IsLoaded)
            QueueInitialization();
        else
            element.Loaded += OnLoaded;

        void OnClosed(object sender, WindowEventArgs args)
        {
            if (args.Handled)
                return;

            closed = true;
            window.Closed -= OnClosed;
#if UNO_WINUI
            OnWindowClosed(window);
#endif
            _window = null;
            _openingWindow = false;
            if (element is not null)
                element.Loaded -= OnLoaded;
            if (shell is null)
                return;

            shell.ClearValue(Navigation.Regions.RegionManager.RegionManagerProperty);
            Navigation.Regions.RegionManager.UpdateRegions();
            MvvmHelpers.ViewAndViewModelAction<IActiveAware>(shell, aware => aware.IsActive = false);
        }

        void OnLoaded(object sender, RoutedEventArgs args)
        {
            element!.Loaded -= OnLoaded;
            QueueInitialization();
        }

        void QueueInitialization()
        {
            // Let XAML finish dispatching Loaded before host configuration can activate WinRT services.
            if (!window.DispatcherQueue.TryEnqueue(CompleteInitialization))
#if UNO_WINUI
                throw new InvalidOperationException("Unable to queue application initialization on the shell dispatcher.");
#else
                throw new InvalidOperationException(NativeResources.CannotQueueWindowInitialization);
#endif
        }

        void CompleteInitialization()
        {
            if (closed)
                return;

            Navigation.Regions.RegionManager.SetRegionManager(shell, RegionManager);
            Navigation.Regions.RegionManager.UpdateRegions();
            if (closed)
                return;

            if (!_initialized)
            {
#if UNO_WINUI
                _host ??= _builder!.Build();
                _builder = null;
                if (closed)
                    return;
#endif
                InitializeModules();
                _initialized = true;
                OnInitialized();
            }

            if (closed)
                return;

#if UNO_WINUI
            if (shell is ILoadableShell loadableShell)
            {
                loadableShell.FinishLoading();
                if (closed)
                    return;
            }
#endif
            MvvmHelpers.ViewAndViewModelAction<IActiveAware>(shell, aware => aware.IsActive = true);
            DispatchLaunches(window);
        }
    }
}
