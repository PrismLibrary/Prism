using Microsoft.Extensions.Logging;
using Moq;
using Prism.Common;
using Prism.DryIoc.Maui.Tests.Mocks.Views;
using Prism.Events;
using Prism.Navigation.Xaml;

namespace Prism.DryIoc.Maui.Tests.Fixtures.Navigation;

public class DeviceBackTests(ITestOutputHelper output) : TestBase(output)
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task RepeatedBackWhileConfirmationIsPending_DoesNotQueueAnotherPop(bool allow, bool withLogger)
    {
        var app = CreateBuilder(prism => prism.RegisterTypes(registry => registry.RegisterForNavigation<MockPendingPage>())
            .CreateWindow("NavigationPage/MockViewA/MockPendingPage")).Build();
        var window = GetWindow(app);
        var navigation = Assert.IsAssignableFrom<NavigationPage>(window.Page);
        var page = Assert.IsType<MockPendingPage>(navigation.CurrentPage);
        var logger = new Mock<ILogger>();
        if (withLogger)
        {
            logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(true);
            var factory = new Mock<ILoggerFactory>();
            factory.Setup(x => x.CreateLogger(typeof(MvvmHelpers).FullName)).Returns(logger.Object);
            var services = new Mock<IServiceProvider>();
            services.Setup(x => x.GetService(typeof(ILoggerFactory))).Returns(factory.Object);
            var handler = new Mock<IViewHandler>();
            handler.SetupGet(x => x.MauiContext).Returns(new MauiContext(services.Object));
            page.Handler = handler.Object;
        }

        var events = new List<NavigationRequestContext>();
        var aggregator = page.GetContainerProvider().Resolve<IEventAggregator>().GetEvent<NavigationRequestEvent>();
        var token = aggregator.Subscribe(events.Add);

        try
        {
            var first = MvvmHelpers.HandleNavigationPageGoBack(navigation);
            await page.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));

            var repeated = Enumerable.Range(0, 8)
                .Select(_ => MvvmHelpers.HandleNavigationPageGoBack(navigation))
                .ToArray();
            var queued = repeated.Count(task => !task.IsCompleted);
            page.Decision.SetResult(allow);
            await Task.WhenAll(repeated.Append(first)).WaitAsync(TimeSpan.FromSeconds(10));

            Assert.Equal(0, queued);
            Assert.Equal(1, page.Confirmations);
            Assert.Equal(allow, Assert.Single(events.Where(x => x.Type == NavigationRequestType.GoBack)).Result.Success);

            if (!allow)
            {
                Assert.Same(page, navigation.CurrentPage);
                page.ResetConfirmation();
                var fresh = MvvmHelpers.HandleNavigationPageGoBack(navigation);
                await page.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
                page.Decision.SetResult(true);
                await fresh.WaitAsync(TimeSpan.FromSeconds(5));
                Assert.Equal(2, page.Confirmations);
            }

            Assert.IsType<MockViewA>(navigation.CurrentPage);
            Assert.Equal(1, page.Destroyed);

            var logs = logger.Invocations.Where(x => x.Method.Name == nameof(ILogger.Log)).ToArray();
            Assert.Equal(withLogger ? repeated.Length : 0, logs.Length);
            Assert.All(logs, log =>
            {
                Assert.Equal(LogLevel.Debug, log.Arguments[0]);
                Assert.Equal("Ignored Device Back (MAUI, pending): MockPendingPage; previous: MockViewA.", log.Arguments[2].ToString());
            });
        }
        finally
        {
            aggregator.Unsubscribe(token);
        }
    }
}
