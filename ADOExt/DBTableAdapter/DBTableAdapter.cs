using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Provides insert, update, delete, and load operations for the entity type
    /// <typeparamref name="T" /> against its mapped database table.
    /// </summary>
    /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
    public class DBTableAdapter<T> : DBTableAdapterContext<T>, IDBTableAdapter<T> where T : new()
    {
        private readonly ISqlInsertTemplate<T> InsertCommand = null;
        private readonly ISqlUpdateTemplate<T> UpdateCommand = null;
        private readonly ISqlDeleteTemplate<T> DeleteCommand = null;
        private readonly ISqlLoadTemplate<T> LoadCommand = null;

        /// <summary>
        /// Initializes a new instance of the <see cref="DBTableAdapter{T}" /> class.
        /// </summary>
        /// <param name="mapping">The table mapping for the entity.</param>
        /// <param name="sqlResolver">The SQL resolver used to obtain the SQL templates.</param>
        public DBTableAdapter(IDBTableMapping<T> mapping, ISqlResolver sqlResolver)
            : base(mapping)
        {
            if (PkColumnsInfo.Count > 0)
            {
                UpdateCommand = sqlResolver.GetUpdateTemplate<T>();
                DeleteCommand = sqlResolver.GetDeleteTemplate<T>();
                LoadCommand = sqlResolver.GetLoadTemplate<T>();
            }
            InsertCommand = sqlResolver.GetInsertTemplate<T>();
        }

        /// <summary>
        /// Truncates string properties of the entity to the maximum length of their mapped
        /// columns, except for CLOB columns.
        /// </summary>
        /// <param name="entity">The entity whose string properties are truncated.</param>
        public virtual void ApplyMaxLength(T entity)
        {
            for (int i = 0; i < AllColumnsInfo.Count; i++)
            {
                var col = AllColumnsInfo[i];
                PropertyInfo property = col.ObjectProperty;
                if (property.PropertyType.Equals(typeof(string)) && col.DataType != "CLOB" && col.CharLength > 0)
                {
                    if (col.PropertyGetter(entity) is string val && val.Length > col.CharLength)
                    {
                        col.PropertySetter(entity, val.Substring(0, (int)col.CharLength));
                    }
                }
            }
        }

        /// <summary>
        /// Generates the SQL statement that deletes the row identified by the primary key
        /// values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated delete SQL statement.</returns>
        /// <exception cref="NotSupportedException">The entity type has no primary key defined.</exception>
        public virtual Sql GetDeleteSql(T obj, string parameterSuffix = null)
        {
            if (DeleteCommand == null)
            {
                throw new NotSupportedException("Delete is not support for this [" + typeof(T).FullName + "], make sure you have primary key defined in Entity Metadata for this type.");
            }
            var sql = DeleteCommand.Generate(obj, parameterSuffix);
            return sql;
        }

        /// <summary>
        /// Deletes the row identified by the primary key values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="conn">The connection wrapper to execute the delete on.</param>
        /// <returns>The number of rows affected by the delete.</returns>
        /// <exception cref="NotSupportedException">The entity type has no primary key defined.</exception>
        public virtual int Delete(T obj, DBConnectionWrapper conn)
        {
            var sql = GetDeleteSql(obj);
            return conn.Execute(sql, false);
        }

        /// <summary>
        /// Generates the SQL statement that loads the row identified by the primary key
        /// values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to load.</param>
        /// <returns>The generated load SQL statement.</returns>
        /// <exception cref="NotSupportedException">The entity type has no primary key defined.</exception>
        private Sql GetLoadSql(T obj)
        {
            if (LoadCommand == null)
            {
                throw new NotSupportedException("Load is not support for this [" + typeof(T).FullName + "], make sure you have primary key defined in Entity Metadata for this type.");
            }
            var sql = LoadCommand.Generate(obj);
            return sql;
        }

        /// <summary>
        /// Loads the row identified by the primary key values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to load.</param>
        /// <param name="conn">The connection wrapper to execute the load on.</param>
        /// <returns>The loaded object, or <see langword="null" /> if no row was found.</returns>
        /// <exception cref="NotSupportedException">The entity type has no primary key defined.</exception>
        public virtual T Load(T obj, DBConnectionWrapper conn)
        {
            var sql = GetLoadSql(obj);
            return conn.Query<T>(sql).FirstOrDefault();
        }

        /// <summary>
        /// Determines the columns to include in the operation based on the optional
        /// <paramref name="properties" /> object. When <paramref name="properties" /> is
        /// <see langword="null" />, all columns are used.
        /// </summary>
        /// <param name="all">The full set of candidate columns.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to use. May be <see langword="null" />.</param>
        /// <param name="operation">The name of the operation, used in error messages.</param>
        /// <returns>The columns to include in the operation.</returns>
        /// <exception cref="ArgumentOutOfRangeException">A property name does not correspond to a mapped column.</exception>
        private IEnumerable<IDBTableColumnMapping<T>> GetSetColumns(IEnumerable<IDBTableColumnMapping<T>> all, object properties, string operation)
        {
            IEnumerable<IDBTableColumnMapping<T>> setCols = all;
            if (properties != null)
            {
                var hash = new HashSet<string>(properties.GetType().GetProperties().Select(i => i.Name));
                setCols = InsertColumnsInfo.Where(i => hash.Remove(i.ObjectProperty.Name)).ToList();
                if (hash.Count > 0)
                {
                    throw new ArgumentOutOfRangeException($"Properties[{string.Join(",", hash)}] are not valid for {operation} operation" +
                        $" or are not defined in type [{typeof(T).FullName}].");
                }
            }
            return setCols;
        }

        /// <summary>
        /// Generates the SQL statement that inserts <paramref name="obj" /> into the table.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to insert. May be <see langword="null" />.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated insert SQL statement.</returns>
        public virtual Sql GetInsertSql(T obj, object properties, string parameterSuffix = null)
        {
            return InsertCommand.Generate(obj, GetSetColumns(InsertColumnsInfo, properties, "Insert()"), parameterSuffix);
        }

        /// <summary>
        /// Inserts <paramref name="obj" /> into the table.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to insert. May be <see langword="null" />.</param>
        /// <param name="result">When this method returns, contains the inserted object.</param>
        /// <param name="conn">The connection wrapper to execute the insert on.</param>
        /// <returns>The number of rows affected by the insert.</returns>
        public virtual int Insert(T obj, object properties, out T result, DBConnectionWrapper conn)
        {
            return InsertCommand.Execute(obj, GetSetColumns(InsertColumnsInfo, properties, "Insert()"), out result, conn);
        }

        /// <summary>
        /// Generates the SQL statement that updates the row identified by the primary key
        /// values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to update. May be <see langword="null" />.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated update SQL statement.</returns>
        /// <exception cref="NotSupportedException">The entity type has no primary key defined.</exception>
        public virtual Sql GetUpdateSql(T obj, object properties, string parameterSuffix = null)
        {
            if (UpdateCommand == null)
            {
                throw new NotSupportedException("Update is not support for this [" + typeof(T).FullName + "], make sure you have primary key defined in Entity Metadata for this type.");
            }
            return UpdateCommand.Generate(obj, GetSetColumns(SetColumnsInfo, properties, "Update()"), parameterSuffix);
        }

        /// <summary>
        /// Updates the row identified by the primary key values of <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to update. May be <see langword="null" />.</param>
        /// <param name="result">When this method returns, contains the updated object.</param>
        /// <param name="conn">The connection wrapper to execute the update on.</param>
        /// <returns>The number of rows affected by the update.</returns>
        /// <exception cref="NotSupportedException">The entity type has no primary key defined.</exception>
        public virtual int Update(T obj, object properties, out T result, DBConnectionWrapper conn)
        {
            if (UpdateCommand == null)
            {
                throw new NotSupportedException("Update is not support for this [" + typeof(T).FullName + "], make sure you have primary key defined in Entity Metadata for this type.");
            }
            return UpdateCommand.Execute(obj, GetSetColumns(SetColumnsInfo, properties, "Update()"), out result, conn);
        }
    }
}
