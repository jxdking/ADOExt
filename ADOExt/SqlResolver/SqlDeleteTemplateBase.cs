using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// The base class for delete SQL templates.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public abstract class SqlDeleteTemplateBase<T, TParameter> : ISqlDeleteTemplate<T>
        where TParameter : IDbDataParameter, new()
    {
        /// <summary>
        /// Generates the SQL statement that deletes the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated delete SQL statement.</returns>
        public abstract Sql Generate(T obj, string parameterSuffix = null);
    }
}
