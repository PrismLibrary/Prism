namespace Prism.Navigation.Regions
{
    /// <summary>
    /// When implemented, allows an instance placed in a <see cref="IRegion"/>
    /// that uses a RegionMemberLifetimeBehavior to indicate
    /// it should be removed when it transitions from an activated to deactivated state.
    /// </summary>
    public interface IRegionMemberLifetime
    {
        /// <summary>
        /// Gets whether the region should retain this instance after deactivation.
        /// </summary>
        /// <value><see langword="true"/> to retain the inactive view in the region; <see langword="false"/> to remove it when the region uses the lifetime behavior.</value>
        bool KeepAlive { get; }
    }
}
