using Microsoft.Extensions.DependencyInjection;
using System;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// The default implementation of <see cref="IDBService" />. Resolves the object mapping
    /// and table adapter for a type from the service provider, and opens connections through
    /// a configured <see cref="ConnectionFactory" />.
    /// </summary>
    public class DBService : IDBService
    {
        private readonly ConnectionFactory connectionFactory;

        /// <summary>
        /// Opens a new database connection.
        /// </summary>
        /// <returns>A new connection wrapper with an open connection.</returns>
        public DBConnectionWrapper OpenConnection() => connectionFactory();

        /// <summary>
        /// Gets the object mapping for <typeparamref name="T" /> from the service provider.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <returns>The object mapping for <typeparamref name="T" />.</returns>
        public IDBObjectMapping<T> GetDBObjectMapping<T>()
        {
            return DBServiceProvider.GetService<IDBObjectMapping<T>>();
        }

        /// <summary>
        /// Gets the table adapter for <typeparamref name="T" /> from the service provider.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The table adapter for <typeparamref name="T" />.</returns>
        public IDBTableAdapter<T> GetDBTableAdapter<T>() where T : new()
        {
            return DBServiceProvider.GetService<IDBTableAdapter<T>>();
        }

        /// <summary>
        /// Gets the service provider that resolves the object mapping and table adapter.
        /// </summary>
        public IServiceProvider DBServiceProvider { get; }
        /// <summary>
        /// Gets the SQL resolver used to generate SQL statements and configure parameters.
        /// </summary>
        public ISqlResolver SqlResolver { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBService" /> class.
        /// </summary>
        /// <param name="sp">The service provider that resolves the object mapping and table adapter.</param>
        /// <param name="sqlResolver">The SQL resolver used to generate SQL statements and configure parameters.</param>
        /// <param name="connectionFactory">The factory used to open new connections.</param>
        public DBService(IServiceProvider sp, ISqlResolver sqlResolver, ConnectionFactory connectionFactory)
        {
            DBServiceProvider = sp;
            SqlResolver = sqlResolver;
            this.connectionFactory = connectionFactory;
        }
    }
}