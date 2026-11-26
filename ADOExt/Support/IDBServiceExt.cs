using System.Data;
using System.Runtime.CompilerServices;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Provides extension methods on <see cref="IDBService" /> for beginning transactions and
    /// generating insert, update, and delete SQL statements.
    /// </summary>
    public static class IDBServiceExt
    {
        /// <summary>
        /// Opens a new connection and begins a transaction on it using the default isolation level.
        /// </summary>
        /// <param name="dbService">The database service to open the connection from.</param>
        /// <returns>A connection wrapper with a started transaction.</returns>
        public static DBConnectionWrapper BeginTransaction(this IDBService dbService)
        {
            var conn = dbService.OpenConnection();
            conn.BeginTransaction();
            return conn;
        }

        /// <summary>
        /// Opens a new connection and begins a transaction on it with the specified isolation level.
        /// </summary>
        /// <param name="dbService">The database service to open the connection from.</param>
        /// <param name="il">The isolation level for the transaction.</param>
        /// <returns>A connection wrapper with a started transaction.</returns>
        public static DBConnectionWrapper BeginTransaction(this IDBService dbService, IsolationLevel il)
        {
            var conn = dbService.OpenConnection();
            conn.BeginTransaction(il);
            return conn;
        }

        /// <summary>
        /// Generates the SQL statement that deletes the row identified by <paramref name="obj" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="dbService">The database service to generate the SQL from.</param>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated delete SQL statement.</returns>
        public static Sql GetDeleteSql<T>(this IDBService dbService, T obj, string parameterSuffix = null) where T: new() { 
            var sql = dbService.GetDBTableAdapter<T>().GetDeleteSql(obj, parameterSuffix);
            return sql;
        }

        /// <summary>
        /// Generates the SQL statement that inserts <paramref name="obj" /> into the table.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="dbService">The database service to generate the SQL from.</param>
        /// <param name="obj">The object to insert.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to insert. May be <see langword="null" />.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated insert SQL statement.</returns>
        public static Sql GetInsertSql<T>(this IDBService dbService, T obj, object properties = null, string parameterSuffix = null) where T: new()
        {
            var sql = dbService.GetDBTableAdapter<T>().GetInsertSql(obj, properties, parameterSuffix);
            return sql;
        }

        /// <summary>
        /// Generates the SQL statement that updates the row identified by <paramref name="obj" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="dbService">The database service to generate the SQL from.</param>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to update. May be <see langword="null" />.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated update SQL statement.</returns>
        public static Sql GetUpdateSql<T>(this IDBService dbService, T obj, object properties = null, string parameterSuffix = null) where T : new() { 
            var sql = dbService.GetDBTableAdapter<T>().GetUpdateSql(obj, properties, parameterSuffix);
            return sql;
        }
    }
}
