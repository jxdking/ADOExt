using System;
using System.Data;
using System.Data.Common;
using System.Runtime.CompilerServices;

namespace MagicEastern.ADOExt.Common.Oracle
{
    /// <summary>
    /// The Oracle implementation of <see cref="SqlResolverBase" />. Builds qualified table
    /// names and generates the column metadata query for Oracle databases.
    /// </summary>
    /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
    public class SqlResolverCommon<TParameter> : SqlResolverBase
        where TParameter : IDbDataParameter, new()
    {

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlResolverCommon{TParameter}" /> class.
        /// </summary>
        /// <param name="sp">The service provider used to resolve the SQL templates.</param>
        public SqlResolverCommon(IServiceProvider sp) : base(sp)
        {
        }

        /// <summary>
        /// Builds the qualified table name for the specified table and schema, using the
        /// <c>schema.table</c> format.
        /// </summary>
        /// <param name="table">The name of the table.</param>
        /// <param name="schema">The schema of the table. May be <see langword="null" /> or empty.</param>
        /// <returns>The qualified table name.</returns>
        public override string GetTableName(string table, string schema)
        {
            string tablename = table;
            if (!string.IsNullOrWhiteSpace(schema))
            {
                tablename = schema + "." + table;
            }
            return tablename;
        }

        /// <summary>
        /// Generates the SQL statement that queries the column metadata of the specified
        /// table from the Oracle data dictionary views.
        /// </summary>
        /// <param name="table">The name of the table.</param>
        /// <param name="schema">The schema of the table. May be <see langword="null" /> or empty.</param>
        /// <returns>The SQL statement that queries the column metadata.</returns>
        /// <exception cref="ArgumentNullException">The table name is null or empty.</exception>
        public override Sql ColumnMetaDataFromTable(string table, string schema)
        {
            if (string.IsNullOrEmpty(table))
            {
                throw new ArgumentNullException("tableName");
            }

            string sqltxt =
                @"select nvl2(p.column_name, 'Y', 'N') pk, c.owner as table_schema, c.table_name, c.column_name, c.data_type, c.char_length, c.data_precision, c.data_scale, c.nullable
                from all_tab_cols c
                    left outer join (
                        select b.column_name
                        from all_constraints a
                            join ALL_CONS_COLUMNS b
                            on (a.constraint_name = b.constraint_name
                              and a.table_name = b.table_name
                              and a.owner = b.owner)
                        where upper(a.table_name) = :tablename {0}
                        and a.constraint_type = 'P') p
                    on (c.column_name = p.column_name)
                where upper(c.table_name) = :tablename {1}";

            if (!string.IsNullOrWhiteSpace(schema))
            {
                sqltxt = string.Format(sqltxt, "and upper(a.owner) = :tableschema", "and upper(c.owner) = :tableschema");
                return new Sql(sqltxt, new TParameter { ParameterName = "tablename", Value = table.ToUpper() }, new TParameter { ParameterName = "tableschema", Value = schema?.ToUpper() });
            }

            sqltxt = string.Format(sqltxt, "", "");
            return new Sql(sqltxt, new TParameter { ParameterName = "tablename", Value = table.ToUpper() });
        }

       
    }


}