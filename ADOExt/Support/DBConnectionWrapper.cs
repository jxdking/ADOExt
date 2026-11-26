using System;
using System.Data;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Wraps a database connection and its associated transaction, providing a convenient way to
    /// manage the connection lifecycle, begin/commit/rollback transactions, and create commands.
    /// </summary>
    public class DBConnectionWrapper : IDisposable
    {
        /// <summary>
        /// Gets the underlying database connection.
        /// </summary>
        public IDbConnection Connection { get; private set; }
        /// <summary>
        /// Gets the current transaction associated with the connection, or <see langword="null" />
        /// if no transaction has been started.
        /// </summary>
        public IDbTransaction Transaction { get; private set; }
        /// <summary>
        /// Gets the database service that provides access to the service provider and SQL resolver.
        /// </summary>
        public IDBService DBService { get; }
        /// <summary>
        /// A factory delegate used to create new commands for the connection.
        /// </summary>
        private readonly Func<IDbCommand> commandFactory;

        /// <summary>
        /// Commits the current transaction and disposes of the wrapper.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The transaction has not started yet or it has already completed.
        /// </exception>
        public void Commit() {
            if (Transaction == null)
            {
                throw new InvalidOperationException("The transaction has not started yet or it has completed already.");
            }
            Transaction.Commit();
            Dispose(true);
        }
        /// <summary>
        /// Rolls back the current transaction and disposes of the wrapper.
        /// </summary>
        /// <exception cref="InvalidOperationException">
        /// The transaction has not started yet or it has already completed.
        /// </exception>
        public void Rollback() {
            if (Transaction == null)
            {
                throw new InvalidOperationException("The transaction has not started yet or it has completed already.");
            }
            Transaction.Rollback();
            Dispose(true);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBConnectionWrapper" /> class.
        /// </summary>
        /// <param name="connection">The database connection to wrap.</param>
        /// <param name="dbService">The database service providing the service provider and SQL resolver.</param>
        /// <param name="commandFactory">A factory delegate used to create new commands.</param>
        /// <param name="transaction">An optional existing transaction to associate with the connection.</param>
        public DBConnectionWrapper(IDbConnection connection, IDBService dbService, Func<IDbCommand> commandFactory, IDbTransaction transaction = null)
        {
            Connection = connection;
            DBService = dbService;
            this.commandFactory = commandFactory;
            Transaction = transaction;
        }

        /// <summary>
        /// Creates a new command using the configured command factory.
        /// </summary>
        /// <returns>A new command instance.</returns>
        public IDbCommand CreateCommand() => commandFactory();
        
        /// <summary>
        /// Begins a new transaction on the connection using the default isolation level.
        /// </summary>
        public void BeginTransaction()
        {
            Transaction = Connection.BeginTransaction();
        }

        /// <summary>
        /// Begins a new transaction on the connection with the specified isolation level.
        /// </summary>
        /// <param name="il">The isolation level for the transaction.</param>
        public void BeginTransaction(IsolationLevel il)
        {
            Transaction = Connection.BeginTransaction(il);
        }

        /// <summary>
        /// Closes the underlying database connection.
        /// </summary>
        public void Close()
        {
            Connection?.Close();
        }

        #region IDisposable Support
        /// <summary>
        /// A flag to detect redundant calls to <see cref="Dispose()" />.
        /// </summary>
        private bool disposedValue = false; // To detect redundant calls
       

        /// <summary>
        /// Releases the managed and unmanaged resources used by the wrapper.
        /// </summary>
        /// <param name="disposing">
        /// <see langword="true" /> to release both managed and unmanaged resources;
        /// <see langword="false" /> to release only unmanaged resources.
        /// </param>
        protected virtual void Dispose(bool disposing)
        {
            if (!disposedValue)
            {
                if (disposing)
                {
                    // TODO: dispose managed state (managed objects).
                    Transaction?.Dispose();
                    Transaction = null;
                    Connection?.Dispose();
                    Connection = null;
                }
                disposedValue = true;
            }
        }

        // This code added to correctly implement the disposable pattern.
        /// <summary>
        /// Rolls back the current transaction (if any) and releases all resources used by the wrapper.
        /// </summary>
        public void Dispose()
        {
            if (Transaction != null)
            {
                Transaction.Rollback();
            }

            Dispose(true);
        }
        #endregion
    }
}
