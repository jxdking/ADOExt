using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Xml;

namespace MagicEastern.ADOExt.Common.SqlServer
{
    /// <summary>
    /// The SQL Server implementation of the delete SQL template. Generates a <c>DELETE</c>
    /// statement that matches the row by its primary key values.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public class SqlDeleteTemplateCommon<T, TParameter> : SqlDeleteTemplateBase<T, TParameter>
        where TParameter : IDbDataParameter, new()
    {
        private DBTableAdapterContext<T> tableContext;
        private string tableName;
        private ISqlResolver sqlResolver;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlDeleteTemplateCommon{T,TParameter}" /> class.
        /// </summary>
        /// <param name="context">The table adapter context for the entity.</param>
        /// <param name="sqlResolver">The SQL resolver used to build the table name and parameters.</param>
        public SqlDeleteTemplateCommon(DBTableAdapterContext<T> context, ISqlResolver sqlResolver)
        {
            tableContext = context;
            tableName = sqlResolver.GetTableName(context.Mapping.TableName, context.Mapping.Schema);
            this.sqlResolver = sqlResolver;
        }

        /// <summary>
        /// Builds the <c>DELETE</c> statement template that matches the row by its primary
        /// key values.
        /// </summary>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The <c>DELETE</c> statement template.</returns>
        private string GetTemplateString(string parameterSuffix = null)
        {

            var template = "delete from " + tableName + " where " + string.Join(" and ", tableContext.PkColumnsInfo.Select(i => "[" + i.ColumnName + "]=@" + i.ColumnName + parameterSuffix));
            return template;
        }

        /// <summary>
        /// Generates the SQL statement that deletes the row identified by the primary key
        /// values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated delete SQL statement.</returns>
        public override Sql Generate(T obj, string parameterSuffix = null)
        {
            var sql = new Sql(GetTemplateString(parameterSuffix), tableContext.PkColumnsInfo.Select(i =>
                (IDbDataParameter)sqlResolver.CreateParameter<T, TParameter>(i, obj, ParameterDirection.Input, parameterSuffix)));
            return sql;
        }

    }
}
