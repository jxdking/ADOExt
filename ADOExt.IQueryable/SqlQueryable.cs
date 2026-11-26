using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace MagicEastern.ADOExt.IQueryable
{
    /// <summary>
    /// A lazily-evaluated LINQ query over a SQL statement. The query is translated to SQL
    /// by <see cref="SqlQueryProvider" /> and executed against the database when enumerated.
    /// </summary>
    /// <typeparam name="T">The type of the row returned by the query.</typeparam>
    public class SqlQueryable<T> : IQueryable<T>, IOrderedQueryable<T>
    {
        /// <summary>The query provider that translates and executes the query.</summary>
        private readonly SqlQueryProvider _providor;

        /// <summary>The LINQ expression tree representing the query.</summary>
        private readonly Expression _expression;

        /// <summary>
        /// Initializes a new root query whose expression is a reference to this instance.
        /// </summary>
        /// <param name="provider">The provider that will translate and execute the query.</param>
        public SqlQueryable(SqlQueryProvider provider)
        {
            _providor = provider;
            _expression = Expression.Constant(this);
        }

        /// <summary>
        /// Initializes a new query node in a LINQ chain.
        /// </summary>
        /// <param name="provider">The provider that will translate and execute the query.</param>
        /// <param name="expression">The expression tree of the query node.</param>
        internal SqlQueryable(SqlQueryProvider provider, Expression expression)
        {
            _providor = provider;
            _expression = expression;
        }

        #region IQueryable
        /// <summary>Gets the type of the row returned by the query.</summary>
        public Type ElementType => typeof(T);

        /// <summary>Gets the LINQ expression tree of the query.</summary>
        public Expression Expression => _expression;

        /// <summary>Gets the provider that translates and executes the query.</summary>
        public IQueryProvider Provider => _providor;

        /// <summary>
        /// Executes the query and returns an enumerator over the resulting rows.
        /// </summary>
        /// <returns>An enumerator that iterates through the rows returned by the query.</returns>
        public IEnumerator<T> GetEnumerator()
        {
            return _providor.Execute<IEnumerable<T>>(_expression).GetEnumerator();
        }

        /// <summary>Executes the query and returns a non-generic enumerator over the resulting rows.</summary>
        /// <returns>An enumerator that iterates through the rows returned by the query.</returns>
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        #endregion
    }
}
