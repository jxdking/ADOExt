using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the operations for generating and executing update SQL statements for an
    /// entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface ISqlUpdateTemplate<T>
    {
        /// <summary>
        /// Executes the update and returns the updated object.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="setCols">The columns to include in the update.</param>
        /// <param name="result">When this method returns, contains the updated object.</param>
        /// <param name="conn">The connection wrapper to execute the update on.</param>
        /// <returns>The number of rows affected by the update.</returns>
        int Execute(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, out T result, DBConnectionWrapper conn);
        /// <summary>
        /// Generates the SQL statement that updates the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="setCols">The columns to include in the update.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated update SQL statement.</returns>
        Sql Generate(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, string parameterSuffix = null);
    }
}