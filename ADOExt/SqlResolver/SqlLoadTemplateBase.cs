using Microsoft.Extensions.Caching.Memory;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// The base class for load SQL templates. Generates a load statement from a template and
    /// the primary key columns of the entity.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public abstract class SqlLoadTemplateBase<T, TParameter> : ISqlLoadTemplate<T>
        where TParameter : IDbDataParameter, new()
    {
        private string Template;
        private readonly ISqlResolver sqlResolver;
        private IEnumerable<IDBTableColumnMapping<T>> PkCols;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlLoadTemplateBase{T,TParameter}" /> class.
        /// </summary>
        /// <param name="pkCols">The primary key columns of the entity.</param>
        /// <param name="template">The SQL template for the load statement.</param>
        /// <param name="sqlResolver">The SQL resolver used to create the parameters.</param>
        public SqlLoadTemplateBase(IEnumerable<IDBTableColumnMapping<T>> pkCols, string template, ISqlResolver sqlResolver)
        {
            PkCols = pkCols;
            Template = template;
            this.sqlResolver = sqlResolver;
        }

        /// <summary>
        /// Generates the SQL statement that loads the row identified by the primary key
        /// values of <paramref name="obj" />. The schema cache priority of the statement is
        /// set to <see cref="CacheItemPriority.NeverRemove" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to load.</param>
        /// <returns>The generated load SQL statement.</returns>
        public Sql Generate(T obj)
        {
            var sql = new Sql(Template, PkCols.Select(i =>
                (IDbDataParameter)sqlResolver.CreateParameter<T, TParameter>(i, obj, ParameterDirection.Input)));
            sql.SchemaCachePriority = CacheItemPriority.NeverRemove;
            return sql;
        }
    }
}
