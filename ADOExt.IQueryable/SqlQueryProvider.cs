using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace MagicEastern.ADOExt.IQueryable
{
    /// <summary>
    /// An <see cref="IQueryProvider" /> that translates a LINQ query expression tree into a SQL
    /// statement and executes it through a <see cref="DBConnectionWrapper" />.
    /// </summary>
    public class SqlQueryProvider : IQueryProvider
    {
        /// <summary>The base SELECT statement that the LINQ chain is appended to.</summary>
        private readonly Sql _sql;

        /// <summary>The database connection used to execute the query.</summary>
        private readonly DBConnectionWrapper _conn;

        /// <summary>Maps a property name to its database column name.</summary>
        private Func<string, string> _getColumnNameFunc;

        /// <summary>The parameter placeholder symbol used by the target database ("@" for SQL Server, ":" for Oracle).</summary>
        private string _paraSymbol;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlQueryProvider" /> class.
        /// </summary>
        /// <param name="sql">The base SELECT statement (without WHERE or ORDER BY) that the LINQ chain is appended to.</param>
        /// <param name="conn">The database connection used to execute the query.</param>
        /// <param name="getColumnNameFunc">A function that maps a property name to its database column name.</param>
        /// <param name="paraSymbol">The parameter placeholder symbol used by the target database.</param>
        public SqlQueryProvider(Sql sql, DBConnectionWrapper conn, Func<string, string> getColumnNameFunc, string paraSymbol)
        {
            _sql = sql;
            _conn = conn;
            _getColumnNameFunc = getColumnNameFunc;
            _paraSymbol = paraSymbol;
        }


        #region IQueryProvider
        /// <summary>
        /// Creates a non-generic query node for the given expression tree.
        /// </summary>
        /// <param name="expression">The LINQ expression tree of the query node.</param>
        /// <returns>A new <see cref="System.Linq.IQueryable" /> wrapping the expression.</returns>
        public System.Linq.IQueryable CreateQuery(Expression expression)
        {
            var elementType = expression.Type.GetSequenceElementType();
            var queryableType = typeof(SqlQueryable<>).MakeGenericType(elementType);
            var ctor = queryableType.GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(SqlQueryProvider), typeof(Expression) },
                null);
            return (System.Linq.IQueryable)ctor.Invoke(new object[] { this, expression });
        }

        /// <summary>
        /// Creates a query node for the given expression tree.
        /// </summary>
        /// <typeparam name="TElement">The type of the row returned by the query.</typeparam>
        /// <param name="expression">The LINQ expression tree of the query node.</param>
        /// <returns>A new <see cref="IQueryable{TElement}" /> wrapping the expression.</returns>
        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
        {
            return new SqlQueryable<TElement>(this, expression);
        }


        /// <summary>Executes the query and materializes the result as a list.</summary>
        /// <typeparam name="T">The type of the row returned by the query.</typeparam>
        /// <param name="sql">The SQL statement to execute.</param>
        /// <param name="conn">The database connection used to execute the query.</param>
        /// <returns>The rows returned by the query.</returns>
        private static List<T> QueryAsList<T>(Sql sql, DBConnectionWrapper conn) where T : new()
        {
            return conn.Query<T>(sql).ToList();
        }

        /// <summary>
        /// Translates the LINQ expression tree into a SQL statement without executing it.
        /// </summary>
        /// <param name="expression">The LINQ expression tree to translate.</param>
        /// <returns>The generated SQL statement, including its bound parameters.</returns>
        public Sql ToSql(Expression expression) {
            var visitor = new SqlExpressionVisitor();
            var ret = visitor.GetSqlQuery(expression, _sql, _getColumnNameFunc, _paraSymbol);
            return ret;
        }


        /// <summary>
        /// Executes the query represented by the expression tree and returns the result.
        /// </summary>
        /// <param name="expression">The LINQ expression tree to execute.</param>
        /// <returns>The query result as a list of rows.</returns>
        public object Execute(Expression expression)
        {
            var elementType = expression.Type.GetSequenceElementType();
            var mi = typeof(SqlQueryProvider).GetMethod(nameof(QueryAsList), BindingFlags.Static | BindingFlags.NonPublic);
            var generic = mi.MakeGenericMethod(elementType);

            var finalSql = ToSql(expression);
            var ret = generic.Invoke(null, new object[] { finalSql, _conn });
            return ret;
        }

        /// <summary>
        /// Executes the query represented by the expression tree and returns the result as <typeparamref name="TResult" />.
        /// </summary>
        /// <typeparam name="TResult">The expected type of the query result.</typeparam>
        /// <param name="expression">The LINQ expression tree to execute.</param>
        /// <returns>The query result cast to <typeparamref name="TResult" />.</returns>
        public TResult Execute<TResult>(Expression expression)
        {
            return (TResult)Execute(expression);
        }
        #endregion


    }
}
