using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Aggregates multiple <see cref="IDBService" /> instances registered under different
    /// configuration names. Calls that do not specify a configuration name are forwarded to
    /// the first registered service, which acts as the default.
    /// </summary>
    public class DBServiceManager : IDBService
    {
        /// <summary>
        /// The registered database services, keyed by configuration name.
        /// </summary>
        private readonly Dictionary<string, IDBService> _DBServices = new Dictionary<string, IDBService>();
        /// <summary>
        /// The first registered service, used as the default for unqualified calls.
        /// </summary>
        private IDBService Default = null;

        /// <summary>
        /// Handles the <see cref="DBServiceManagerBuilder.ConfigAdded" /> event and records
        /// the newly registered service.
        /// </summary>
        /// <param name="sender">The builder that raised the event.</param>
        /// <param name="args">The event arguments carrying the configuration name and service provider.</param>
        private void AddConfig(object sender, ConfigAddedEventArgs args)
        {
            var svc = args.ServiceProvider.GetService<IDBService>();
            _DBServices[args.ConfigName] = svc;
            if (Default == null)
            {
                Default = svc;
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBServiceManager" /> class.
        /// </summary>
        /// <param name="builder">The builder used to register named database service configurations.</param>
        public DBServiceManager(DBServiceManagerBuilder builder)
        {
            builder.ConfigAdded += AddConfig;
        }

        #region IDBService
        /// <summary>
        /// Gets the SQL resolver of the default service.
        /// </summary>
        public ISqlResolver SqlResolver => Default.SqlResolver;

        /// <summary>
        /// Gets the service provider of the default service.
        /// </summary>
        public IServiceProvider DBServiceProvider => Default.DBServiceProvider;

        /// <summary>
        /// Opens a new connection using the default service.
        /// </summary>
        /// <returns>A new connection wrapper with an open connection.</returns>
        public DBConnectionWrapper OpenConnection() => Default.OpenConnection();

        /// <summary>
        /// Gets the object mapping for <typeparamref name="T" /> from the default service.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <returns>The object mapping for <typeparamref name="T" />.</returns>
        public IDBObjectMapping<T> GetDBObjectMapping<T>() => Default.GetDBObjectMapping<T>();

        /// <summary>
        /// Gets the table adapter for <typeparamref name="T" /> from the default service.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The table adapter for <typeparamref name="T" />.</returns>
        public IDBTableAdapter<T> GetDBTableAdapter<T>() where T : new() => Default.GetDBTableAdapter<T>();
        #endregion

        /// <summary>
        /// Gets the database service registered under the specified configuration name.
        /// </summary>
        /// <param name="schema">The configuration name of the service to retrieve.</param>
        /// <returns>The database service registered under the specified name.</returns>
        /// <exception cref="Exception">No service is registered under the specified name.</exception>
        public IDBService this[string schema]
        {
            get
            {
                if (!_DBServices.TryGetValue(schema, out IDBService svr))
                {
                    throw new Exception($"DBService for [name:{schema}] is not registered.");
                }
                return svr;
            }
        }
    }
}
