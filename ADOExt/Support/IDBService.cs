using System;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the operations for accessing a database: opening connections, resolving the
    /// object mapping and table adapter for a type, and providing the SQL resolver.
    /// </summary>
    public interface IDBService
    {
        /// <summary>
        /// Gets the service provider that resolves the object mapping and table adapter.
        /// </summary>
        IServiceProvider DBServiceProvider { get; }
        /// <summary>
        /// Gets the SQL resolver used to generate SQL statements and configure parameters.
        /// </summary>
        ISqlResolver SqlResolver { get; }

        /// <summary>
        /// Opens a new database connection.
        /// </summary>
        /// <returns>A new connection wrapper with an open connection.</returns>
        DBConnectionWrapper OpenConnection();
        /// <summary>
        /// Gets the object mapping for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <returns>The object mapping for <typeparamref name="T" />.</returns>
        IDBObjectMapping<T> GetDBObjectMapping<T>();
        /// <summary>
        /// Gets the table adapter for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The table adapter for <typeparamref name="T" />.</returns>
        IDBTableAdapter<T> GetDBTableAdapter<T>() where T : new();
    }
}