using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Provides extension methods on <see cref="Sql" /> and parameter collections for building
    /// SQL statements incrementally.
    /// </summary>
    public static class SqlExt
    {
        /// <summary>
        /// Appends the specified SQL fragment and parameter to the statement when the parameter
        /// value is not null or an empty string.
        /// </summary>
        /// <param name="sql">The statement to append to.</param>
        /// <param name="txt">The SQL fragment to append.</param>
        /// <param name="para">The parameter whose value determines whether the fragment is appended.</param>
        /// <returns><see langword="true" /> if the fragment was appended; otherwise <see langword="false" />.</returns>
        public static bool AppendIfNotNull(this Sql sql, string txt, IDbDataParameter para)
        {
            var p = para.Value;
            if (p != null && (!string.IsNullOrWhiteSpace(p as string) || !(p is string)))
            {
                sql.Text += " " + txt;
                sql.Parameters.Add(para);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Adds a parameter to the dictionary, keyed by its name.
        /// </summary>
        /// <param name="dic">The parameter dictionary to add to.</param>
        /// <param name="para">The parameter to add.</param>
        public static void Add(this Dictionary<string, IDbDataParameter> dic, IDbDataParameter para)
        {
            dic[para.ParameterName] = para;
        }

        /// <summary>
        /// Adds a parameter to the statement, keyed by its name.
        /// </summary>
        /// <param name="sql">The statement to add the parameter to.</param>
        /// <param name="para">The parameter to add.</param>
        /// <returns>The statement, for chaining.</returns>
        public static Sql AddParameter(this Sql sql, IDbDataParameter para) {
            sql.Parameters[para.ParameterName] = para;
            return sql;
        }

        /// <summary>
        /// Adds a parameter for each public property of the specified object to the statement,
        /// using the property name as the parameter name.
        /// </summary>
        /// <param name="sql">The statement to add the parameters to.</param>
        /// <param name="parameters">The object whose properties provide the parameter names and values.</param>
        /// <returns>The statement, for chaining.</returns>
        public static Sql AddParameters(this Sql sql, object parameters) {
            foreach (var p in parameters.GetType().GetProperties()) {
                sql.Parameters[p.Name] = new Parameter(p.Name, p.GetValue(parameters));
            }
            return sql;
        }
    }
}