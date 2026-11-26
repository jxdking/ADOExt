using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Describes the mapping between a property of <typeparamref name="T" /> and a database
    /// column.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface IDBColumnMapping<T>
    {
        /// <summary>
        /// Gets the name of the database column.
        /// </summary>
        string ColumnName { get; }
        /// <summary>
        /// Gets a value indicating whether the column is excluded from insert statements.
        /// </summary>
        bool NoInsert { get; }
        /// <summary>
        /// Gets a value indicating whether the column is excluded from update statements.
        /// </summary>
        bool NoUpdate { get; }
        /// <summary>
        /// Gets the property of the entity that is mapped to the column.
        /// </summary>
        PropertyInfo ObjectProperty { get; }
        /// <summary>
        /// Gets the database type of the column.
        /// </summary>
        DbType DbType { get; }
        /// <summary>
        /// Gets a value indicating whether the column is required.
        /// </summary>
        bool Required { get; }
        /// <summary>
        /// Gets the compiled function that reads the property value from the entity.
        /// </summary>
        Func<T, object> PropertyGetter { get; }

        /// <summary>
        /// Gets the compiled setter that reads the column value from a data record and assigns
        /// it to the property.
        /// </summary>
        /// <param name="fieldType">The type returned by the data reader for this column.</param>
        /// <returns>
        /// A setter action that does not handle <see cref="DBNull" />. The caller must check
        /// for <see cref="DBNull" /> before invoking it.
        /// </returns>
        Action<T, IDataRecord, int> GetPropSetterForRecord(Type fieldType);
        /// <summary>
        /// Gets the compiled action that assigns a value to the property on the entity.
        /// </summary>
        Action<T, object> PropertySetter { get; }
    }

    /// <summary>
    /// Provides extension methods on <see cref="IDBColumnMapping{T}" /> collections for
    /// building an object from a set of column values.
    /// </summary>
    public static class IDBColumnMappingExt
    {
        /// <summary>
        /// Creates a new instance of <typeparamref name="T" /> and assigns the values from
        /// <paramref name="colNameAndValue" /> to the mapped properties.
        /// </summary>
        /// <typeparam name="T">The entity type. Must have a parameterless constructor.</typeparam>
        /// <param name="mapping">The column mappings for the entity.</param>
        /// <param name="colNameAndValue">The column values, keyed by column name.</param>
        /// <returns>A new instance of <typeparamref name="T" /> with the mapped values assigned.</returns>
        public static T Parse<T>(this IEnumerable<IDBColumnMapping<T>> mapping, Dictionary<string, object> colNameAndValue) where T : new()
        {
            var result = new T();
            foreach (var c in mapping)
            {   
                if (colNameAndValue.TryGetValue(c.ColumnName, out var val))
                {
                    c.PropertySetter(result, val);
                }
            }
            return result;
        }
    }
}