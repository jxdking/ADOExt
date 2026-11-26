namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the operations for generating load SQL statements for an entity type.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface ISqlLoadTemplate<T>
    {
        /// <summary>
        /// Generates the SQL statement that loads the row identified by <paramref name="obj" />.
        /// </summary>
        /// <param name="obj">The object whose primary key values identify the row to load.</param>
        /// <returns>The generated load SQL statement.</returns>
        Sql Generate(T obj);
    }
}