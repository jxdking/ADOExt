using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt.Common.Oracle
{
    /// <summary>
    /// Provides helper methods for building Oracle SQL statements with returning columns
    /// and a row count output parameter.
    /// </summary>
    internal static class SqlTemplateUtil
    {
        /// <summary>
        /// The name of the output parameter that receives the number of affected rows.
        /// </summary>
        internal static readonly string RowCountParaName = "sql_nor";

        /// <summary>
        /// Gets the columns that can be returned by an Oracle <c>RETURNING</c> clause,
        /// excluding LONG and CLOB columns.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="context">The table adapter context for the entity.</param>
        /// <returns>The columns that can be returned by the <c>RETURNING</c> clause.</returns>
        internal static IEnumerable<IDBTableColumnMapping<T>> GetReturningCols<T>(DBTableAdapterContext<T> context)
        {
            var returningCols = context.Mapping.ColumnMappingList.Where(i => i.DataType != "LONG" && i.DataType != "CLOB");
            return returningCols;
        }

        /// <summary>
        /// Builds a SQL statement with input, input/output, and output parameters for the
        /// specified columns, and appends the row count output parameter.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
        /// <param name="obj">The entity that provides the parameter values.</param>
        /// <param name="sqltxt">The SQL statement text.</param>
        /// <param name="inputCols">The columns used as input parameters.</param>
        /// <param name="returnCols">The columns used as output parameters.</param>
        /// <param name="sqlResolver">The SQL resolver used to create and configure the parameters.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The built SQL statement.</returns>
        internal static Sql GenerateSql<T, TParameter>(T obj, string sqltxt, IEnumerable<IDBTableColumnMapping<T>> inputCols, IEnumerable<IDBTableColumnMapping<T>> returnCols
            , ISqlResolver sqlResolver, string parameterSuffix = null)
            where TParameter : IDbDataParameter, new()
        {
            var sql = new Sql(sqltxt, returnCols.Select(i => (IDbDataParameter)sqlResolver.CreateParameter<T, TParameter>(i, obj, ParameterDirection.Output, parameterSuffix)));

            foreach (var c in inputCols)
            {
                if (sql.Parameters.TryGetValue(c.ColumnName + parameterSuffix, out var p)) {
                    sqlResolver.ConfigureParameter(p, c, obj, ParameterDirection.InputOutput, parameterSuffix);
                } else {
                    p = sqlResolver.CreateParameter<T, TParameter>(c, obj, ParameterDirection.Input, parameterSuffix);
                    sql.Parameters.Add(p);
                }
            }

            sql.Parameters.Add(new TParameter { ParameterName = RowCountParaName, Value = -1, Direction = ParameterDirection.Output });
            return sql;
        }
    }
}
