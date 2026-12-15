using Prism.Ioc;

namespace Prism.Modularity
{
    /// <summary>
    /// Defines the contract for the modules deployed in the application.
    /// </summary>
    public interface IModule
    {
        /// <summary>
        /// Registers the module's services and other container entries before the module is initialized.
        /// </summary>
        /// <param name="containerRegistry">The registry used to add the module's dependencies.</param>
        void RegisterTypes(IContainerRegistry containerRegistry);

        /// <summary>
        /// Runs after this module's registrations have been applied. Use it for initialization that needs those services.
        /// </summary>
        /// <param name="containerProvider">The provider used to resolve services during initialization.</param>
        void OnInitialized(IContainerProvider containerProvider);
    }
}
