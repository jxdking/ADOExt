using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// The base class for update SQL templates. Provides a default implementation of
    /// <see cref="Execute" /> that generates the SQL and executes it as a non-query command.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public abstract class SqlUpdateTemplateBase<T> : ISqlUpdateTemplate<T>
    {
        /// <summary>
        /// Generates the SQL statement that updates the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="setCols">The columns to include in the update.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated update SQL statement.</returns>
        public abstract Sql Generate(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, string parameterSuffix = null);

        /// <summary>
        /// Executes the update and returns the number of affected rows. The default
        /// implementation does not populate <paramref name="result" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="setCols">The columns to include in the update.</param>
        /// <param name="result">When this method returns, contains the updated object. The default implementation sets this to <see langword="null" />.</param>
        /// <param name="conn">The connection wrapper to execute the update on.</param>
        /// <returns>The number of rows affected by the update.</returns>
        public virtual int Execute(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, out T result, DBConnectionWrapper conn)
        {
            var sql = Generate(obj, setCols);
            result = default(T);
            return conn.Execute(sql, false);
        }
    }
}
