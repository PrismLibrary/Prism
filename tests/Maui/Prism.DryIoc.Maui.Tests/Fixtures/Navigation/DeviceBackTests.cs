using Prism.Common;
using Prism.DryIoc.Maui.Tests.Mocks.Views;
using Prism.Events;
using Prism.Navigation.Xaml;

namespace Prism.DryIoc.Maui.Tests.Fixtures.Navigation;

public class DeviceBackTests(ITestOutputHelper output) : TestBase(output)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RepeatedBackWhileConfirmationIsPending_DoesNotQueueAnotherPop(bool allow)
    {
        var app = CreateBuilder(prism => prism.RegisterTypes(registry => registry.RegisterForNavigation<MockPendingPage>())
            .CreateWindow("NavigationPage/MockViewA/MockPendingPage")).Build();
        var window = GetWindow(app);
        var navigation = Assert.IsAssignableFrom<NavigationPage>(window.Page);
        var page = Assert.IsType<MockPendingPage>(navigation.CurrentPage);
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
        }
        finally
        {
            aggregator.Unsubscribe(token);
        }
    }
}
