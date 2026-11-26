namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the operations for generating delete SQL statements for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface ISqlDeleteTemplate<T>
    {
        /// <summary>
        /// Generates the SQL statement that deletes the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to delete.</param>
        /// <param name="parameterSuffix">An optional suffix appended to each parameter name.</param>
        /// <returns>The generated delete SQL statement.</returns>
        Sql Generate(T obj, string parameterSuffix = null);
    }
}