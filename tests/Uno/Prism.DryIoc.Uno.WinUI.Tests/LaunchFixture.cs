#nullable enable
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Uno.UI.Hosting;
using Xunit;

namespace Prism.DryIoc.Uno.WinUI.Tests;

public class LaunchFixture
{
    [StaFact]
    public async Task WindowlessLaunchCanStartTheHostLaterAndReuseTheContainer()
    {
        LaunchApplication? app = null;
        var host = UnoPlatformHostBuilder.Create()
            .App(() => app = new LaunchApplication())
            .UseWin32()
            .Build();

        host.Run();

        Assert.NotNull(app);
        await app.Checks;
    }

    private sealed class LaunchApplication : PrismApplication
    {
        private readonly List<LaunchActivatedEventArgs> _requested = new();
        private readonly List<LaunchActivatedEventArgs> _delivered = new();
        private TaskCompletionSource _activated = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _registrations;
        private int _builds;
        private int _modules;
        private int _initializations;
        private LaunchActivatedEventArgs? _builderArgs;
        private bool _loadedAtBuild;
        private Consumer? _moduleConsumer;
        private bool _activatedBeforeReady;

        public Task Checks { get; private set; } = null!;

        protected override bool RequiresWindow(LaunchActivatedEventArgs args)
        {
            _requested.Add(args);
            return _requested.Count > 1;
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            _registrations++;
            containerRegistry.RegisterSingleton<Marker>();
        }

        protected override void ConfigureApp(IApplicationBuilder builder) => _builderArgs = builder.Arguments;

        protected override UIElement CreateShell() => new TestShell();

        protected override void ConfigureServices(IServiceCollection services)
        {
            _builds++;
            _loadedAtBuild = Container.Resolve<Window>().Content is TestShell { IsLoaded: true };
            services.AddSingleton(provider => new Consumer(provider.GetRequiredService<Marker>()));
        }

        protected override void InitializeModules()
        {
            _modules++;
            _moduleConsumer = Container.Resolve<Consumer>();
            base.InitializeModules();
        }

        protected override void OnInitialized() => _initializations++;

        protected override void OnLaunchActivated(LaunchActivatedEventArgs args)
        {
            _delivered.Add(args);
            if (_delivered.Count == 1)
                Checks = CheckLaunchesAsync();
            else
            {
                _activatedBeforeReady |= _initializations != 1 || Container.Resolve<Window>().Content is not TestShell { Finished: true };
                _activated.TrySetResult();
            }
        }

        private void Launch() =>
            OnLaunched((LaunchActivatedEventArgs)RuntimeHelpers.GetUninitializedObject(typeof(LaunchActivatedEventArgs)));

        private async Task CheckLaunchesAsync()
        {
            try
            {
                Assert.Empty(ApplicationHelper.Windows);
                Assert.Throws<InvalidOperationException>(() => Host);
                var singleton = Container.Resolve<Marker>();
                await Task.Yield();

                Launch();
                Launch();
                Launch();
                Assert.Single(_delivered);
                Assert.Equal(0, _builds);
                await _activated.Task.WaitAsync(TimeSpan.FromSeconds(15));

                Assert.Equal(_requested, _delivered);
                Assert.Same(_requested[1], _builderArgs);
                Assert.True(_loadedAtBuild);
                Assert.Same(singleton, _moduleConsumer!.Marker);
                Assert.Same(singleton, Host.Services.GetRequiredService<Marker>());
                var host = Host;
                var window = Container.Resolve<Window>();
                var shell = Assert.IsType<TestShell>(window.Content);
                Assert.True(shell.Finished);
                Launch();
                Assert.Equal(_requested, _delivered);
                Assert.Same(shell, Container.Resolve<Window>().Content);

                // Close the next window before its queued initialization can run.
                window.Close();
                _activated = new(TaskCreationOptions.RunContinuationsAsynchronously);
                Launch();
                Container.Resolve<Window>().Close();
                Launch();
                await _activated.Task.WaitAsync(TimeSpan.FromSeconds(15));

                Assert.Equal(_requested, _delivered);
                Assert.NotSame(window, Assert.Single(Container.Resolve<IEnumerable<Window>>()));
                Assert.True(Assert.IsType<TestShell>(Container.Resolve<Window>().Content).Finished);
                Assert.Same(host, Host);
                Assert.Same(singleton, Container.Resolve<Marker>());
                Assert.False(_activatedBeforeReady);
                Assert.Equal(1, _registrations);
                Assert.Equal(1, _builds);
                Assert.Equal(1, _modules);
                Assert.Equal(1, _initializations);
            }
            finally
            {
                Exit();
            }
        }
    }

    private sealed class TestShell : Grid, ILoadableShell
    {
        public bool Finished { get; private set; }
        public void FinishLoading() => Finished = true;
    }

    internal sealed class Marker { }
    internal sealed record Consumer(Marker Marker);
}
