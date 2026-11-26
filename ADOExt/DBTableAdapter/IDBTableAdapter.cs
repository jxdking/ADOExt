namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the insert, update, delete, and load operations for an entity type against
    /// its mapped database table.
    /// </summary>
    /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
    public interface IDBTableAdapter<T> where T : new()
    {
        /// <summary>
        /// Truncates string properties of the entity to the maximum length of their mapped
        /// columns.
        /// </summary>
        /// <param name="entity">The entity whose string properties are truncated.</param>
        void ApplyMaxLength(T entity);

        /// <summary>
        /// Generates the SQL statement that deletes the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated delete SQL statement.</returns>
        Sql GetDeleteSql(T obj, string parameterSuffix = null);
        /// <summary>
        /// Deletes the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="conn">The connection wrapper to execute the delete on.</param>
        /// <returns>The number of rows affected by the delete.</returns>
        int Delete(T obj, DBConnectionWrapper conn);

        /// <summary>
        /// Generates the SQL statement that inserts <paramref name="obj" /> into the table.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to insert. May be <see langword="null" />.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated insert SQL statement.</returns>
        Sql GetInsertSql(T obj, object properties, string parameterSuffix = null);
        /// <summary>
        /// Inserts <paramref name="obj" /> into the table.
        /// </summary>
        /// <param name="obj">The object to insert.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to insert. May be <see langword="null" />.</param>
        /// <param name="result">When this method returns, contains the inserted object.</param>
        /// <param name="conn">The connection wrapper to execute the insert on.</param>
        /// <returns>The number of rows affected by the insert.</returns>
        int Insert(T obj, object properties, out T result, DBConnectionWrapper conn);

        /// <summary>
        /// Loads the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to load.</param>
        /// <param name="conn">The connection wrapper to execute the load on.</param>
        /// <returns>The loaded object, or <see langword="null" /> if no row was found.</returns>
        T Load(T obj, DBConnectionWrapper conn);

        /// <summary>
        /// Generates the SQL statement that updates the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to update. May be <see langword="null" />.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated update SQL statement.</returns>
        Sql GetUpdateSql(T obj, object properties, string parameterSuffix = null);
        /// <summary>
        /// Updates the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to update.</param>
        /// <param name="properties">An optional object whose properties restrict the columns to update. May be <see langword="null" />.</param>
        /// <param name="result">When this method returns, contains the updated object.</param>
        /// <param name="conn">The connection wrapper to execute the update on.</param>
        /// <returns>The number of rows affected by the update.</returns>
        int Update(T obj, object properties, out T result, DBConnectionWrapper conn);

    }
}