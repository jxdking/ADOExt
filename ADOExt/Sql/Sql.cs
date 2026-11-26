using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Represents a SQL statement together with its parameters. The statement can be attached
    /// to a command, after which the parameters are converted to the native parameter type of
    /// the connection.
    /// </summary>
    public class Sql
    {
        private string text;

        /// <summary>
        /// Gets or sets the SQL statement text. Setting a new value invalidates the attached
        /// <see cref="Command" />.
        /// </summary>
        public string Text
        {
            get => text; 
            set
            {
                text = value;
                Command = null;
            }
        }

        /// <summary>
        /// Gets or sets the parameters of the statement, keyed by parameter name.
        /// </summary>
        public Dictionary<string, IDbDataParameter> Parameters { get; set; }

        /// <summary>
        /// Gets the command that the statement is attached to, or <see langword="null" /> if it
        /// has not been attached yet.
        /// </summary>
        public IDbCommand Command { get; private set; }

        /// <summary>
        /// When the SQL is a query command, the application caches the data reader's schema to
        /// speed up object mapping. This property sets the priority of that cache entry.
        /// </summary>
        public CacheItemPriority SchemaCachePriority { get; set; } = CacheItemPriority.Low;

        /// <summary>
        /// Initializes the statement text and parameters. Throws an exception if the statement
        /// text is null or empty.
        /// </summary>
        /// <param name="cmdText">The SQL statement text.</param>
        /// <param name="parameters">The parameters of the statement.</param>
        /// <exception cref="ArgumentNullException">The statement text is null or empty.</exception>
        protected virtual void Init(string cmdText, IEnumerable<IDbDataParameter> parameters)
        {
            if (string.IsNullOrWhiteSpace(cmdText))
            {
                throw new ArgumentNullException("sql text is required!");
            }
            Parameters = parameters.ToDictionary(i => i.ParameterName);
            Text = cmdText;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Sql" /> class with the specified
        /// statement text and parameters.
        /// </summary>
        /// <param name="cmdText">The SQL statement text.</param>
        /// <param name="parameters">The parameters of the statement.</param>
        public Sql(string cmdText, IEnumerable<IDbDataParameter> parameters)
        {
            Init(cmdText, parameters);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Sql" /> class with the specified
        /// statement text and parameters.
        /// </summary>
        /// <param name="cmdText">The SQL statement text.</param>
        /// <param name="parameters">The parameters of the statement.</param>
        public Sql(string cmdText, params IDbDataParameter[] parameters)
        {
            Init(cmdText, parameters);
        }

        /// <summary>
        /// Attaches the statement to the specified command, converting each parameter to the
        /// native parameter type of the connection when necessary.
        /// </summary>
        /// <param name="command">The command to attach the statement to.</param>
        public void SetupCommand(IDbCommand command) {
            foreach (var p in Parameters.Values.ToList()) {
                if (p is Parameter) {
                    // p has to be transformed to native Parameter type.
                    var native = command.CreateParameter();
                    native.ParameterName = p.ParameterName;
                    native.Value = p.Value;
                    native.Direction = p.Direction;
                    Scrub(native);
                    command.Parameters.Add(native);
                    Parameters[p.ParameterName] = native;
                    continue;
                }

                // p should be a native type, such as SqlParameter, or OracleParameter.
                Scrub(p);
                command.Parameters.Add(p);
            }
            Command = command;
        }

        /// <summary>
        /// Normalizes a parameter: replaces a null value with <see cref="DBNull.Value" /> and
        /// removes the size limitation of output parameters.
        /// </summary>
        /// <param name="parameter">The parameter to normalize.</param>
        private void Scrub(IDbDataParameter parameter)
        {
            if (parameter.Value == null)
            {
                parameter.Value = DBNull.Value;
            }
            if (parameter.Direction != ParameterDirection.Input)
            {
                parameter.Size = short.MaxValue; // remove the size limitation of the parameter.
            }
        }

        /// <summary>
        /// Returns the SQL statement text.
        /// </summary>
        /// <returns>The SQL statement text.</returns>
        public override string ToString()
        {
            return Text;
        }

        /// <summary>
        /// Implicitly converts a string to a <see cref="Sql" /> instance with no parameters.
        /// </summary>
        /// <param name="cmdText">The SQL statement text.</param>
        public static implicit operator Sql(string cmdText) => new Sql(cmdText);
    }
}
