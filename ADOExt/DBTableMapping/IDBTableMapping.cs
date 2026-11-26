using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Maps the properties of <typeparamref name="T" /> to the columns of a database table.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface IDBTableMapping<T>
    {
        /// <summary>
        /// Gets the column mappings for the table, in property declaration order.
        /// </summary>
        List<IDBTableColumnMapping<T>> ColumnMappingList { get; }
        /// <summary>
        /// Gets the schema of the database table.
        /// </summary>
        string Schema { get; }
        /// <summary>
        /// Gets the name of the database table.
        /// </summary>
        string TableName { get; }
    }
}