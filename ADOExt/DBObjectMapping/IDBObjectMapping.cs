using System;
using System.Collections.Generic;
using System.Data;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Maps the properties of <typeparamref name="T" /> to database columns and provides
    /// compiled setters that assign data reader values to the object's properties.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface IDBObjectMapping<T>
    {
        /// <summary>
        /// Gets the column mappings for the entity, in property declaration order.
        /// </summary>
        List<IDBColumnMapping<T>> ColumnMappingList { get; }

        /// <summary>
        /// Gets the compiled setters that assign the data reader values to the object's
        /// properties. The result is cached using the SQL statement text as the key.
        /// </summary>
        /// <param name="sql">The SQL statement being executed.</param>
        /// <param name="reader">The data record providing the column metadata.</param>
        /// <returns>
        /// An array of setters, one per mapped column. The setters only assign values that
        /// are not <see cref="DBNull" />, so use them only on newly initialized objects so
        /// that untouched properties keep their default values.
        /// </returns>
        //Action<T, IDataRecord>[] GetDataReaderSetters(IDataRecord reader);

        Action<T, IDataRecord>[] GetDataReaderSetters(Sql sql, IDataRecord reader);
    }
}