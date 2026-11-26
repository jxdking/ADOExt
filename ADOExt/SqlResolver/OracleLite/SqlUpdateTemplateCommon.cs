using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt.Common.OracleLite
{
    /// <summary>
    /// The Oracle Lite implementation of the update SQL template. Generates an
    /// <c>UPDATE</c> statement that matches the row by its primary key values.
    /// </summary>
    /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public class SqlUpdateTemplateCommon<T, TParameter> : SqlUpdateTemplateBase<T>
        where T : new()
        where TParameter : IDbDataParameter, new()
    {
        private readonly DBTableAdapterContext<T> context;
        private readonly ISqlResolver sqlResolver;
        private string tableName;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlUpdateTemplateCommon{T,TParameter}" /> class.
        /// </summary>
        /// <param name="context">The table adapter context for the entity.</param>
        /// <param name="sqlResolver">The SQL resolver used to build the table name and parameters.</param>
        public SqlUpdateTemplateCommon(DBTableAdapterContext<T> context, ISqlResolver sqlResolver)
        {
            tableName = sqlResolver.GetTableName(context.Mapping.TableName, context.Mapping.Schema);
            this.context = context;
            this.sqlResolver = sqlResolver;
        }


        /// <summary>
        /// Generates the SQL statement that updates the row identified by the primary key
        /// values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="setCols">The columns to include in the update.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated update SQL statement.</returns>
        public override Sql Generate(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, string parameterSuffix = null)
        {
            if (!(setCols is List<IDBTableColumnMapping<T>> cols))
            {
                cols = setCols.ToList();
            }
            var sqltxt = $"update {tableName} set {string.Join(",", cols.Select(i => i.ColumnName + "=:" + i.ColumnName + parameterSuffix))} " +
                $"where " + string.Join(" and ", context.PkColumnsInfo.Select(i => i.ColumnName + "=:" + i.ColumnName + parameterSuffix));
            return new Sql(sqltxt, cols.Concat(context.PkColumnsInfo).Select(i => (IDbDataParameter)sqlResolver.CreateParameter<T, TParameter>(i, obj, ParameterDirection.Input, parameterSuffix)));
        }
    }
}
