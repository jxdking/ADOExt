using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Provides extension methods on <see cref="DBConnectionWrapper" /> for executing SQL
    /// queries, retrieving results, and performing table adapter operations.
    /// </summary>
    public static class DBConnectionWrapperExt
    {
        /// <summary>
        /// Attaches the underlying connection and, if present, the current transaction to the command.
        /// </summary>
        /// <param name="command">The command to attach the connection to.</param>
        /// <param name="conn">The connection wrapper providing the connection and transaction.</param>
        private static void AttachConnection(IDbCommand command, DBConnectionWrapper conn)
        {
            command.Connection = conn.Connection;
            if (conn.Transaction != null)
            {   
                command.Transaction = conn.Transaction;
            }
        }

        /// <summary>
        /// Creates an <see cref="IDbCommand" /> for the given SQL, reusing the cached command on
        /// <see cref="Sql.Command" /> when available, otherwise building a new one from the SQL text.
        /// </summary>
        /// <param name="sql">The SQL statement and parameters.</param>
        /// <param name="conn">The connection wrapper to create the command from.</param>
        /// <returns>The command ready for execution.</returns>
        private static IDbCommand CreateCommand(Sql sql, DBConnectionWrapper conn)
        {
            if (sql.Command != null)
            {
                AttachConnection(sql.Command, conn);
                return sql.Command;
            }
            var command = conn.CreateCommand();
            command.CommandText = sql.Text;
            AttachConnection(command, conn);
            sql.SetupCommand(command);
            return command;
        }

        /// <summary>
        /// Executes the SQL query and returns the result set as a <see cref="DataTable" />.
        /// </summary>
        /// <param name="conn">The connection wrapper to execute the query on.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <returns>A <see cref="DataTable" /> containing the query results.</returns>
        public static DataTable Query(this DBConnectionWrapper conn, Sql sql)
        {
            IDbCommand command = CreateCommand(sql, conn);
            using (var reader = command.ExecuteReader())
            {
                var dt = new DataTable();
                dt.Load(reader);
                return dt;
            }
        }

        /// <summary>
        /// Executes the SQL query and maps each row to an instance of <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The type to map each row to. Must have a parameterless constructor.</typeparam>
        /// <param name="conn">The connection wrapper to execute the query on.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <returns>An enumerable of <typeparamref name="T" /> mapped from the query results.</returns>
        /// <exception cref="SqlCmdException">A database error occurred while executing the query.</exception>
        public static IEnumerable<T> Query<T>(this DBConnectionWrapper conn, Sql sql) where T : new()
        {
            var objectMapping = conn.DBService.GetDBObjectMapping<T>();

            IDbCommand command = CreateCommand(sql, conn);
            IDataReader reader;
            try
            {
                reader = command.ExecuteReader();
            }
            catch (DbException ex)
            {
                throw new SqlCmdException("Error occurred when running SQL!", sql, ex);
            }

            var setters = objectMapping.GetDataReaderSetters(sql, reader);

            // reader will be closed inside reader.AsEnumerable();
            return reader.AsEnumerable(setters);
        }

        /// <summary>
        /// Executes the SQL and returns the first column of the first row as <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The type to convert the scalar value to.</typeparam>
        /// <param name="conn">The connection wrapper to execute the query on.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <returns>The scalar value converted to <typeparamref name="T" />, or <see langword="null" /> if the value is <see cref="DBNull" />.</returns>
        /// <exception cref="SqlCmdException">A database error occurred while executing the query.</exception>
        public static T GetSingleValue<T>(this DBConnectionWrapper conn, Sql sql)
        {
            IDbCommand command = CreateCommand(sql, conn);

            try
            {
                object val = command.ExecuteScalar();
                return ParseFromDBValue<T>(val);
            }
            catch (DbException ex)
            {
                throw new SqlCmdException("Error occurred when running SQL!", sql, ex);
            }
        }

        /// <summary>
        /// Executes the SQL and returns the first column of each row as <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The type to convert each value to.</typeparam>
        /// <param name="conn">The connection wrapper to execute the query on.</param>
        /// <param name="sql">The SQL query to execute.</param>
        /// <returns>An enumerable of the first column values converted to <typeparamref name="T" />.</returns>
        /// <exception cref="SqlCmdException">A database error occurred while executing the query.</exception>
        public static IEnumerable<T> GetFirstColumn<T>(this DBConnectionWrapper conn, Sql sql)
        {
            IDbCommand command = CreateCommand(sql, conn);

            IDataReader reader;
            try
            {
                reader = command.ExecuteReader();
            }
            catch (DbException ex)
            {
                throw new SqlCmdException("Error occurred when running SQL!", sql, ex);
            }

            return reader.AsEnumerable().Transform(record => ParseFromDBValue<T>(record.GetValue(0)));
        }

        /// <summary>
        /// Yields the parameters from the collection whose direction is <see cref="ParameterDirection.InputOutput" />,
        /// <see cref="ParameterDirection.Output" />, or <see cref="ParameterDirection.ReturnValue" />.
        /// </summary>
        /// <param name="paras">The parameter collection to inspect.</param>
        /// <returns>An enumerable of the output and return-value parameters.</returns>
        private static IEnumerable<IDataParameter> GetOutputParameters(IDataParameterCollection paras)
        {
            for (int i = 0; i < paras.Count; i++)
            {
                var p = (IDataParameter)paras[i];
                if (p.Direction == ParameterDirection.InputOutput || p.Direction == ParameterDirection.Output || p.Direction == ParameterDirection.ReturnValue)
                {
                    yield return p;
                }
            }
        }

        /// <summary>
        /// Executes a non-query SQL command and returns the number of affected rows.
        /// </summary>
        /// <param name="conn">The connection wrapper to execute the command on.</param>
        /// <param name="sql">The SQL command to execute.</param>
        /// <param name="storeProcedure">
        /// <see langword="true" /> to treat the SQL as a stored procedure; otherwise <see langword="false" />.
        /// </param>
        /// <returns>The number of rows affected by the command.</returns>
        /// <exception cref="SqlCmdException">A database error occurred while executing the command.</exception>
        public static int Execute(this DBConnectionWrapper conn, Sql sql, bool storeProcedure = false)
        {
            return Execute(conn, sql, out _, storeProcedure);
        }

        /// <summary>
        /// Executes a non-query SQL command and returns the number of affected rows along with the
        /// output and return-value parameters.
        /// </summary>
        /// <param name="conn">The connection wrapper to execute the command on.</param>
        /// <param name="sql">The SQL command to execute.</param>
        /// <param name="outputParameters">
        /// When this method returns, contains the parameters whose direction is
        /// <see cref="ParameterDirection.InputOutput" />, <see cref="ParameterDirection.Output" />,
        /// or <see cref="ParameterDirection.ReturnValue" />.
        /// </param>
        /// <param name="storeProcedure">
        /// <see langword="true" /> to treat the SQL as a stored procedure; otherwise <see langword="false" />.
        /// </param>
        /// <returns>The number of rows affected by the command.</returns>
        /// <exception cref="SqlCmdException">A database error occurred while executing the command.</exception>
        public static int Execute(this DBConnectionWrapper conn, Sql sql, out IEnumerable<IDataParameter> outputParameters
            , bool storeProcedure = false)
        {
            IDbCommand command = CreateCommand(sql, conn);
            if (storeProcedure) { command.CommandType = CommandType.StoredProcedure; }

            int ret;
            try
            {
                ret = command.ExecuteNonQuery();
                outputParameters = GetOutputParameters(command.Parameters);
            }
            catch (DbException ex)
            {
                throw new SqlCmdException("Error occurred when running SQL!", sql, ex);
            }

            return ret;
        }

        /// <summary>
        /// Converts a database value to <typeparamref name="T" />, handling <see cref="DBNull" />,
        /// direct type matches, and nullable value types.
        /// </summary>
        /// <typeparam name="T">The target type.</typeparam>
        /// <param name="obj">The value returned from the database.</param>
        /// <returns>The value converted to <typeparamref name="T" />, or <see langword="null" /> if the value is <see cref="DBNull" />.</returns>
        private static T ParseFromDBValue<T>(object obj)
        {
            if (obj == null || DBNull.Value.Equals(obj))
            {
                return (T)(object)null;
            }
            if (obj is T val)
            {
                return val;
            }
            var ut = Nullable.GetUnderlyingType(typeof(T));
            if (ut == obj.GetType()) { return (T)obj; }
            var t = ut ?? typeof(T);
            return (T)Convert.ChangeType(obj, t);
        }

        /// <summary>
        /// Loads the object from the database using the table adapter for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="conn">The connection wrapper to execute the load on.</param>
        /// <param name="obj">The object identifying the row to load.</param>
        /// <returns>The loaded object.</returns>
        public static T Load<T>(this DBConnectionWrapper conn, T obj) where T : new()
        {
            var ta = conn.DBService.GetDBTableAdapter<T>();
            return ta.Load(obj, conn);
        }

        /// <summary>
        /// Deletes the object from the database using the table adapter for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="conn">The connection wrapper to execute the delete on.</param>
        /// <param name="obj">The object identifying the row to delete.</param>
        /// <returns>The number of rows affected by the delete.</returns>
        public static int Delete<T>(this DBConnectionWrapper conn, T obj) where T : new()
        {
            var ta = conn.DBService.GetDBTableAdapter<T>();
            return ta.Delete(obj, conn);
        }

        /// <summary>
        /// Inserts the object into the database using the table adapter for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="conn">The connection wrapper to execute the insert on.</param>
        /// <param name="obj">The object to insert.</param>
        /// <param name="properties">Additional properties to include in the insert.</param>
        /// <param name="result">When this method returns, contains the inserted object.</param>
        /// <returns>The number of rows affected by the insert.</returns>
        public static int Insert<T>(this DBConnectionWrapper conn, T obj, object properties, out T result) where T : new()
        {
            var ta = conn.DBService.GetDBTableAdapter<T>();
            return ta.Insert(obj, properties, out result, conn);
        }

        /// <summary>
        /// Inserts the object into the database using the table adapter for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="conn">The connection wrapper to execute the insert on.</param>
        /// <param name="obj">The object to insert.</param>
        /// <param name="properties">Additional properties to include in the insert. May be <see langword="null" />.</param>
        /// <returns>The number of rows affected by the insert.</returns>
        public static int Insert<T>(this DBConnectionWrapper conn, T obj, object properties = null) where T : new()
        {
            var ta = conn.DBService.GetDBTableAdapter<T>();
            return ta.Insert(obj, properties, out _, conn);
        }

        /// <summary>
        /// Updates the object in the database using the table adapter for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="conn">The connection wrapper to execute the update on.</param>
        /// <param name="obj">The object identifying the row to update.</param>
        /// <param name="properties">Additional properties to include in the update.</param>
        /// <param name="result">When this method returns, contains the updated object.</param>
        /// <returns>The number of rows affected by the update.</returns>
        public static int Update<T>(this DBConnectionWrapper conn, T obj, object properties, out T result) where T : new()
        {
            var ta = conn.DBService.GetDBTableAdapter<T>();
            return ta.Update(obj, properties, out result, conn);
        }

        /// <summary>
        /// Updates the object in the database using the table adapter for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="conn">The connection wrapper to execute the update on.</param>
        /// <param name="obj">The object identifying the row to update.</param>
        /// <param name="properties">Additional properties to include in the update. May be <see langword="null" />.</param>
        /// <returns>The number of rows affected by the update.</returns>
        public static int Update<T>(this DBConnectionWrapper conn, T obj, object properties = null) where T : new()
        {
            var ta = conn.DBService.GetDBTableAdapter<T>();
            return ta.Update(obj, properties, out _, conn);
        }
    }

}
