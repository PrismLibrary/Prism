using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Prism.Navigation.Regions;
using Xunit;

namespace Prism.WinUI.Tests;

public sealed class NativeWinUIContractTests
{
    [Fact]
    public void ApplicationTypesUseTheNativeWinUIBaseAndDoNotExposeTheUnoLoadingHook()
    {
        Assert.Equal(typeof(Application), typeof(PrismApplicationBase).BaseType);
        Assert.Equal(typeof(PrismApplicationBase), typeof(DryIoc.PrismApplication).BaseType);
        Assert.Null(typeof(PrismApplicationBase).Assembly.GetType("Prism.ILoadableShell"));
        Assert.DoesNotContain(typeof(PrismApplicationBase).Assembly.GetReferencedAssemblies(),
            reference => reference.Name?.StartsWith("Uno", StringComparison.OrdinalIgnoreCase) == true);
    }

    [Fact]
    public void NativeNavigationAdaptersBindToWindowsAppSdkControls()
    {
        Assert.Equal(typeof(RegionAdapterBase<NavigationView>), typeof(NavigationViewRegionAdapter).BaseType);
        Assert.Equal(typeof(RegionAdapterBase<ContentControl>), typeof(ContentControlRegionAdapter).BaseType);
        Assert.Equal(typeof(RegionAdapterBase<ItemsControl>), typeof(ItemsControlRegionAdapter).BaseType);
    }
}
