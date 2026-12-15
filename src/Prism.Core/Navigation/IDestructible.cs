namespace Prism.Navigation
{
    /// <summary>
    /// Provides a cleanup callback for views and view models at a Prism navigation or region teardown boundary.
    /// </summary>
    public interface IDestructible
    {
        /// <summary>
        /// Releases resources owned by the view or view model, such as event subscriptions.
        /// </summary>
        /// <remarks>Deactivation alone need not invoke this method. This contract does not replace IDisposable or transfer ownership of injected services.</remarks>
        void Destroy();
    }
}
