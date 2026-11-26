using Microsoft.Extensions.DependencyInjection;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Provides extension methods on <see cref="IServiceCollection" /> for registering
    /// the database service manager.
    /// </summary>
    public static class ServiceExt
    {
        /// <summary>
        /// Registers a <see cref="DBServiceManager" /> as a singleton and returns a builder
        /// used to register named database service configurations.
        /// </summary>
        /// <param name="services">The service collection to register the manager on.</param>
        /// <returns>A builder used to register named database service configurations.</returns>
        public static DBServiceManagerBuilder AddDBServiceManager(this IServiceCollection services)
        {
            var builder = new DBServiceManagerBuilder();
            var manager = new DBServiceManager(builder);
            services.AddSingleton(manager);
            return builder;
        }
    }
}
