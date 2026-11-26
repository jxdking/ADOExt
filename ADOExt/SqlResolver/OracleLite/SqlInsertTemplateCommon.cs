using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;


namespace MagicEastern.ADOExt.Common.OracleLite
{
    /// <summary>
    /// The Oracle Lite implementation of the insert SQL template. Generates an
    /// <c>INSERT</c> statement for the specified columns.
    /// </summary>
    /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public class SqlInsertTemplateCommon<T, TParameter> : SqlInsertTemplateBase<T>
        where TParameter : IDbDataParameter, new()
        where T : new()
    {
        private readonly ISqlResolver sqlResolver;
        private string tableName;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlInsertTemplateCommon{T,TParameter}" /> class.
        /// </summary>
        /// <param name="context">The table adapter context for the entity.</param>
        /// <param name="sqlResolver">The SQL resolver used to build the table name and parameters.</param>
        public SqlInsertTemplateCommon(DBTableAdapterContext<T> context, ISqlResolver sqlResolver)
        {
            tableName = sqlResolver.GetTableName(context.Mapping.TableName, context.Mapping.Schema);
            this.sqlResolver = sqlResolver;
        }



        /// <summary>
        /// Generates the SQL statement that inserts <paramref name="obj" /> into the table.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="setCols">The columns to include in the insert.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated insert SQL statement.</returns>
        public override Sql Generate(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, string parameterSuffix = null)
        {
            if (!(setCols is List<IDBTableColumnMapping<T>> cols))
            {
                cols = setCols.ToList();
            }

            string sqltxt = $"insert into {tableName} ({string.Join(",", cols.Select(i => i.ColumnName))}) values (:{string.Join(",:", cols.Select(i => i.ColumnName + parameterSuffix))})";
            return new Sql(sqltxt, cols.Select(i => (IDbDataParameter)sqlResolver.CreateParameter<T, TParameter>(i, obj, ParameterDirection.Input, parameterSuffix)));
        }
    }
}
