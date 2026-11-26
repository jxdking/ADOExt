using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt.Common.SqlServer
{
    /// <summary>
    /// The SQL Server implementation of the load SQL template. Generates a <c>SELECT</c>
    /// statement that retrieves the row by its primary key values.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public class SqlLoadTemplateCommon<T, TParameter> : SqlLoadTemplateBase<T, TParameter>
        where TParameter : IDbDataParameter, new()
    {


        /// <summary>
        /// Initializes a new instance of the <see cref="SqlLoadTemplateCommon{T,TParameter}" /> class.
        /// </summary>
        /// <param name="context">The table adapter context for the entity.</param>
        /// <param name="sqlResolver">The SQL resolver used to build the table name and parameters.</param>
        public SqlLoadTemplateCommon(DBTableAdapterContext<T> context, ISqlResolver sqlResolver) :
            base(context.PkColumnsInfo, GetTemplateString(context, sqlResolver), sqlResolver)
        {
        }

        /// <summary>
        /// Builds the <c>SELECT</c> statement template that retrieves the row by its primary
        /// key values.
        /// </summary>
        /// <param name="context">The table adapter context for the entity.</param>
        /// <param name="sqlResolver">The SQL resolver used to build the table name.</param>
        /// <returns>The <c>SELECT</c> statement template.</returns>
        private static string GetTemplateString(DBTableAdapterContext<T> context, ISqlResolver sqlResolver)
        {
            var tablename = sqlResolver.GetTableName(context.Mapping.TableName, context.Mapping.Schema);
            var template = "select [" + string.Join("],[", context.AllColumnsInfo) + "] from " + tablename + " where " + string.Join(" and ", context.PkColumnsInfo.Select(i => "[" + i.ColumnName + "]=@" + i.ColumnName));
            return template;
        }

    }
}
