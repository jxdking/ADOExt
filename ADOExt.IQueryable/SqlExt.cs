using System;
using System.Collections.Generic;
using System.Text;
using System.Linq;

namespace MagicEastern.ADOExt.IQueryable
{
    /// <summary>
    /// Extension methods that create LINQ queryable objects from a base SQL statement
    /// and that extract the generated SQL from a query.
    /// </summary>
    public static class SqlExt
    {
        /// <summary>
        /// Determines whether the database service targets Oracle by inspecting the
        /// concrete type of its <see cref="IDBService.SqlResolver" />.
        /// </summary>
        /// <param name="db">The database service to inspect.</param>
        /// <returns><c>true</c> when the resolver is an Oracle resolver; otherwise <c>false</c>.</returns>
        private static bool IsOracle(this IDBService db)
        {
            string typename = db.SqlResolver.GetType().FullName;
            return typename == "MagicEastern.ADOExt.Oracle.SqlResolver"
                || typename == "MagicEastern.ADOExt.Oracle.Core.SqlResolver";
        }

        /// <summary>
        /// Determines whether the database service targets SQL Server by inspecting the
        /// concrete type of its <see cref="IDBService.SqlResolver" />.
        /// </summary>
        /// <param name="db">The database service to inspect.</param>
        /// <returns><c>true</c> when the resolver is the SQL Server resolver; otherwise <c>false</c>.</returns>
        private static bool IsSqlServer(this IDBService db)
        {
            return db.SqlResolver.GetType().FullName == "MagicEastern.ADOExt.SqlServer.SqlResolver";
        }

        /// <summary>
        /// Creates a LINQ queryable object over the given base SQL statement.
        /// </summary>
        /// <typeparam name="T">The type of the row returned by the query.</typeparam>
        /// <param name="sql">The base SELECT statement (without WHERE or ORDER BY) to query against.</param>
        /// <param name="conn">The database connection used to execute the query.</param>
        /// <returns>A queryable object that can be filtered, ordered, and paged with LINQ.</returns>
        /// <exception cref="NotSupportedException">The database is neither SQL Server nor Oracle.</exception>
        public static IQueryable<T> AsQueryable<T>(this Sql sql, DBConnectionWrapper conn) {
            var colmapping = conn.DBService.GetDBObjectMapping<T>().ColumnMappingList.ToDictionary(i => i.ObjectProperty.Name, i => i.ColumnName);

            string paraSymbol;
            if (conn.DBService.IsSqlServer()) {
                paraSymbol = "@";
            } else if (conn.DBService.IsOracle()) {
                paraSymbol = ":";
            } else {
                throw new NotSupportedException();
            }

            var provider = new SqlQueryProvider(sql, conn, (n) => colmapping[n], paraSymbol);

            var ret = new SqlQueryable<T>(provider);
            return ret;
        }


        /// <summary>
        /// Translates a LINQ query into its SQL statement without executing it.
        /// </summary>
        /// <typeparam name="T">The type of the row returned by the query.</typeparam>
        /// <param name="query">The LINQ query created by <see cref="AsQueryable{T}(Sql, DBConnectionWrapper)" />.</param>
        /// <returns>The generated SQL statement, including its bound parameters.</returns>
        /// <exception cref="ArgumentException"><paramref name="query" /> is not a <see cref="SqlQueryable{T}" />.</exception>
        public static Sql ToSql<T>(this IQueryable<T> query) {
            if (!(query is SqlQueryable<T>)) {
                throw new ArgumentException("[query] has to be SqlQueryable<T> type.");
            }
            return (query.Provider as SqlQueryProvider).ToSql(query.Expression);

        } 
    }
}
