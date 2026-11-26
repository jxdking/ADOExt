using System;
using System.Data.Common;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Represents an error that occurred while executing a SQL command.
    /// </summary>
    public class SqlCmdException : DbException
    {
        /// <summary>
        /// Gets the SQL statement that was being executed when the error occurred.
        /// </summary>
        public Sql Sql { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlCmdException" /> class.
        /// </summary>
        /// <param name="message">The message that describes the error.</param>
        /// <param name="sql">The SQL statement that was being executed.</param>
        /// <param name="innerException">The exception that is the cause of this exception.</param>
        public SqlCmdException(string message, Sql sql, Exception innerException) : base(message, innerException)
        {
            Sql = sql;
        }
    }
}
