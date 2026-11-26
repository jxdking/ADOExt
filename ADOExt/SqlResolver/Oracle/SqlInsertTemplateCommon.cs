using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;


namespace MagicEastern.ADOExt.Common.Oracle
{
    /// <summary>
    /// The Oracle implementation of the insert SQL template. Generates an anonymous PL/SQL
    /// block that inserts the row and returns the column values and the number of affected
    /// rows.
    /// </summary>
    /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public class SqlInsertTemplateCommon<T, TParameter> : SqlInsertTemplateBase<T>
        where TParameter : IDbDataParameter, new()
        where T : new()
    {
        private readonly DBTableAdapterContext<T> context;
        private readonly ISqlResolver sqlResolver;
        private string Template;
        private string TemplateAllCol;
        private int ColCount;
        private List<IDBTableColumnMapping<T>> ReturnCols;
        /// <summary>
        /// Initializes a new instance of the <see cref="SqlInsertTemplateCommon{T,TParameter}" /> class
        /// and builds the PL/SQL insert template.
        /// </summary>
        /// <param name="context">The table adapter context for the entity.</param>
        /// <param name="sqlResolver">The SQL resolver used to build the table name and parameters.</param>
        public SqlInsertTemplateCommon(DBTableAdapterContext<T> context, ISqlResolver sqlResolver)
        {
            var tablename = sqlResolver.GetTableName(context.Mapping.TableName, context.Mapping.Schema);
            ReturnCols = SqlTemplateUtil.GetReturningCols(context).ToList();

            Template = "begin\r\n";
            Template += "insert into " + tablename + "({0}) values ({1}) returning " + string.Join(",", ReturnCols.Select(i => i.ColumnName)) + " into :" + string.Join(",:", ReturnCols.Select(i => i.ColumnName)) + ";\r\n";
            Template += ":sql_nor := sql%ROWCOUNT;\r\n";
            Template += "end;";

            TemplateAllCol = string.Format(Template, string.Join(",", context.InsertColumnsInfo.Select(i => i.ColumnName)), ":" + string.Join(",:", context.InsertColumnsInfo.Select(i => i.ColumnName)));
            ColCount = context.InsertColumnsInfo.Count;
            this.context = context;
            this.sqlResolver = sqlResolver;
        }

        /// <summary>
        /// Executes the insert and returns the inserted object, built from the returning
        /// column values.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="setCols">The columns to include in the insert.</param>
        /// <param name="result">When this method returns, contains the inserted object.</param>
        /// <param name="conn">The connection wrapper to execute the insert on.</param>
        /// <returns>The number of rows affected by the insert.</returns>
        public override int Execute(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, out T result, DBConnectionWrapper conn)
        {
            var sql = Generate(obj, setCols);
            conn.Execute(sql, out var outParas, false);
            var paraDic = outParas.ToDictionary(i => i.ParameterName, i => DBNull.Value.Equals(i.Value) ? null : i.Value);

            result = context.AllColumnsInfo.Parse(paraDic);
            return (int)paraDic[SqlTemplateUtil.RowCountParaName];
        }

        /// <summary>
        /// Generates the PL/SQL block that inserts <paramref name="obj" /> into the table and
        /// returns the column values and the number of affected rows.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="setCols">The columns to include in the insert.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name. Must be <see langword="null" /> or empty.</param>
        /// <returns>The generated insert SQL statement.</returns>
        /// <exception cref="NotSupportedException">The parameter suffix is not null or empty.</exception>
        public override Sql Generate(T obj, IEnumerable<IDBTableColumnMapping<T>> setCols, string parameterSuffix = null)
        {
            if (!string.IsNullOrWhiteSpace(parameterSuffix))
            {
                throw new NotSupportedException("Not null parameterSuffix is not supported.");
            }


            if (!(setCols is List<IDBTableColumnMapping<T>> cols))
            {
                cols = setCols.ToList();
            }
            string sqltxt = cols.Count == ColCount ? TemplateAllCol
                : string.Format(Template, string.Join(",", cols.Select(i => i.ColumnName)), ":" + string.Join(",:", cols.Select(i => i.ColumnName)));

            return SqlTemplateUtil.GenerateSql<T, TParameter>(obj, sqltxt, cols, ReturnCols, sqlResolver);
        }
    }
}
