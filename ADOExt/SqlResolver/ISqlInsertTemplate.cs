using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the operations for generating and executing insert SQL statements for an
    /// entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface ISqlInsertTemplate<T>
    {
        /// <summary>
        /// Executes the insert and returns the inserted object.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="setCols">The columns to include in the insert.</param>
        /// <param name="result">When this method returns, contains the inserted object.</param>
        /// <param name="conn">The connection wrapper to execute the insert on.</param>
        /// <returns>The number of rows affected by the insert.</returns>
        int Execute(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, out T result, DBConnectionWrapper conn);
        /// <summary>
        /// Generates the SQL statement that inserts <paramref name="obj" /> into the table.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="setCols">The columns to include in the insert.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated insert SQL statement.</returns>
        Sql Generate(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, string parameterSuffix = null);
    }
}