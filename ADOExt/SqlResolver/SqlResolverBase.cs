using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;
using Microsoft.Extensions.DependencyInjection;


namespace MagicEastern.ADOExt
{
    /// <summary>
    /// The base class for SQL resolvers. Resolves the SQL templates for an entity type from
    /// the service provider and provides a default implementation of parameter configuration.
    /// </summary>
    public abstract class SqlResolverBase : ISqlResolver
    {
        private readonly IServiceProvider DBServiceProvider;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqlResolverBase" /> class.
        /// </summary>
        /// <param name="sp">The service provider used to resolve the SQL templates.</param>
        public SqlResolverBase(IServiceProvider sp)
        {
            this.DBServiceProvider = sp;
        }

        /// <summary>
        /// Generates the SQL statement that queries the column metadata of the specified table.
        /// </summary>
        /// <param name="table">The name of the table.</param>
        /// <param name="schema">The schema of the table. May be <see langword="null" /> or empty.</param>
        /// <returns>The SQL statement that queries the column metadata.</returns>
        public abstract Sql ColumnMetaDataFromTable(string table, string schema);
        /// <summary>
        /// Builds the qualified table name for the specified table and schema.
        /// </summary>
        /// <param name="table">The name of the table.</param>
        /// <param name="schema">The schema of the table. May be <see langword="null" /> or empty.</param>
        /// <returns>The qualified table name.</returns>
        public abstract string GetTableName(string table, string schema);
        /// <summary>
        /// Configures a parameter for the specified column, entity, and direction. The default
        /// implementation sets the database type, name, direction, and value of the parameter.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="p">The parameter to configure.</param>
        /// <param name="col">The column mapping for the parameter.</param>
        /// <param name="obj">The entity that provides the parameter value.</param>
        /// <param name="direction">The direction of the parameter.</param>
        /// <param name="parameterSuffix">An optional suffix appended to the parameter name.</param>
        public virtual void ConfigureParameter<T>(IDbDataParameter p, IDBTableColumnMapping<T> col, T obj, ParameterDirection direction, string parameterSuffix = null) {
            p.DbType = col.DbType;
            p.ParameterName = col.ColumnName + parameterSuffix;
            p.Direction = direction;

            if (direction == ParameterDirection.Input || direction == ParameterDirection.InputOutput)
            {
                p.Value = col.PropertyGetter(obj);
            }
        }

        /// <summary>
        /// Gets the delete SQL template for <typeparamref name="T" /> from the service provider.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The delete SQL template.</returns>
        public ISqlDeleteTemplate<T> GetDeleteTemplate<T>() where T : new()
        {
            return DBServiceProvider.GetService<ISqlDeleteTemplate<T>>();
        }

        /// <summary>
        /// Gets the insert SQL template for <typeparamref name="T" /> from the service provider.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The insert SQL template.</returns>
        public ISqlInsertTemplate<T> GetInsertTemplate<T>() where T : new()
        {
            return DBServiceProvider.GetService<ISqlInsertTemplate<T>>();
        }

        /// <summary>
        /// Gets the load SQL template for <typeparamref name="T" /> from the service provider.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The load SQL template.</returns>
        public ISqlLoadTemplate<T> GetLoadTemplate<T>() where T : new()
        {
            return DBServiceProvider.GetService<ISqlLoadTemplate<T>>();
        }

        /// <summary>
        /// Gets the update SQL template for <typeparamref name="T" /> from the service provider.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The update SQL template.</returns>
        public ISqlUpdateTemplate<T> GetUpdateTemplate<T>() where T : new()
        {
            return DBServiceProvider.GetService<ISqlUpdateTemplate<T>>();
        }
    }
}
