using System.Data;
using System.Xml.Schema;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the operations for resolving SQL statements and configuring parameters for a
    /// specific database provider. Also serves as an extension anchor for provider-specific
    /// helpers.
    /// </summary>
    public interface ISqlResolver
    {
        /// <summary>
        /// Builds the qualified table name for the specified table and schema.
        /// </summary>
        /// <param name="table">The name of the table.</param>
        /// <param name="schema">The schema of the table. May be <see langword="null" /> or empty.</param>
        /// <returns>The qualified table name.</returns>
        string GetTableName(string table, string schema);
        /// <summary>
        /// Generates the SQL statement that queries the column metadata of the specified table.
        /// </summary>
        /// <param name="table">The name of the table.</param>
        /// <param name="schema">The schema of the table. May be <see langword="null" /> or empty.</param>
        /// <returns>The SQL statement that queries the column metadata.</returns>
        Sql ColumnMetaDataFromTable(string table, string schema);
        /// <summary>
        /// Gets the insert SQL template for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The insert SQL template.</returns>
        ISqlInsertTemplate<T> GetInsertTemplate<T>() where T : new();
        /// <summary>
        /// Gets the update SQL template for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The update SQL template.</returns>
        ISqlUpdateTemplate<T> GetUpdateTemplate<T>() where T : new();
        /// <summary>
        /// Gets the load SQL template for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The load SQL template.</returns>
        ISqlLoadTemplate<T> GetLoadTemplate<T>() where T : new();
        /// <summary>
        /// Gets the delete SQL template for <typeparamref name="T" />.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <returns>The delete SQL template.</returns>
        ISqlDeleteTemplate<T> GetDeleteTemplate<T>() where T : new();
        /// <summary>
        /// Configures a parameter for the specified column, entity, and direction.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="p">The parameter to configure.</param>
        /// <param name="col">The column mapping for the parameter.</param>
        /// <param name="obj">The entity that provides the parameter value.</param>
        /// <param name="direction">The direction of the parameter.</param>
        /// <param name="parameterSuffix">An optional suffix appended to the parameter name.</param>
        void ConfigureParameter<T>(IDbDataParameter p, IDBTableColumnMapping<T> col, T obj, ParameterDirection direction, string parameterSuffix = null);
    }

    /// <summary>
    /// Provides extension methods on <see cref="ISqlResolver" /> for creating parameters.
    /// </summary>
    public static class ISqlResolverExtension
    {
        /// <summary>
        /// Creates a new parameter of the specified type and configures it for the given
        /// column, entity, and direction.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <typeparam name="TParameter">The parameter type. Must implement <see cref="IDbDataParameter" /> and have a parameterless constructor.</typeparam>
        /// <param name="sqlResolver">The SQL resolver used to configure the parameter.</param>
        /// <param name="col">The column mapping for the parameter.</param>
        /// <param name="obj">The entity that provides the parameter value.</param>
        /// <param name="direction">The direction of the parameter.</param>
        /// <param name="parameterSuffix">An optional suffix appended to the parameter name.</param>
        /// <returns>The configured parameter.</returns>
        public static TParameter CreateParameter<T, TParameter>(this ISqlResolver sqlResolver, IDBTableColumnMapping<T> col, T obj, ParameterDirection direction, string parameterSuffix = null) where TParameter : IDbDataParameter, new()
        {
            TParameter p = new TParameter();
            sqlResolver.ConfigureParameter(p, col, obj, direction, parameterSuffix);
            return p;
        }
    }
}