using System;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Carries the configuration name and service provider of a newly registered
    /// database service configuration.
    /// </summary>
    internal class ConfigAddedEventArgs : EventArgs
    {
        /// <summary>The configuration name of the registered service.</summary>
        public string ConfigName;
        /// <summary>The service provider that resolves the registered service.</summary>
        public IServiceProvider ServiceProvider;
    }

    /// <summary>
    /// A delegate that handles the <see cref="DBServiceManagerBuilder.ConfigAdded" /> event.
    /// </summary>
    /// <param name="sender">The builder that raised the event.</param>
    /// <param name="args">The event arguments carrying the configuration name and service provider.</param>
    internal delegate void ConfigAddedHandler(object sender, ConfigAddedEventArgs args);

    /// <summary>
    /// Builds a <see cref="DBServiceManager" /> by registering named database service
    /// configurations, each backed by its own service provider.
    /// </summary>
    public class DBServiceManagerBuilder
    {
        /// <summary>
        /// Raised when a new database service configuration is added.
        /// </summary>
        internal event ConfigAddedHandler ConfigAdded;

        /// <summary>
        /// Registers a database service configuration under the specified name.
        /// </summary>
        /// <param name="name">The configuration name to register the service under.</param>
        /// <param name="serviceProvider">The service provider that resolves the service and its dependencies.</param>
        public void AddConfig(string name, IServiceProvider serviceProvider)
        {
            var args = new ConfigAddedEventArgs
            {
                ConfigName = name,
                ServiceProvider = serviceProvider
            };
            ConfigAdded(this, args);
        }
    }
}
