using MagicEastern.CachedFunc2;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;

//using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Carries the SQL statement and data record used to build the data reader setters.
    /// Equality is based on the SQL statement text, which is used as the cache key.
    /// </summary>
    internal class ReaderSettersFactoryPara : IEquatable<ReaderSettersFactoryPara>
    {
        /// <summary>The SQL statement being executed.</summary>
        public Sql Sql;
        /// <summary>The data record providing the column metadata.</summary>
        public IDataRecord Reader;

        /// <summary>
        /// Determines whether this instance and another instance have the same SQL statement text.
        /// </summary>
        /// <param name="other">The instance to compare with.</param>
        /// <returns><see langword="true" /> if the SQL statement texts are equal; otherwise <see langword="false" />.</returns>
        public bool Equals(ReaderSettersFactoryPara other)
        {
            return this.Sql.Text.Equals(other?.Sql.Text);
        }
        /// <summary>
        /// Determines whether this instance and the specified object have the same SQL statement text.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        /// <returns><see langword="true" /> if the objects are equal; otherwise <see langword="false" />.</returns>
        public override bool Equals(object obj)
        {
            if (obj is ReaderSettersFactoryPara para)
            {
                return Equals(para);
            }
            return false;
        }

        /// <summary>
        /// Returns the hash code of the SQL statement text.
        /// </summary>
        /// <returns>A hash code for this instance.</returns>
        public override int GetHashCode()
        {
            return this.Sql.Text.GetHashCode();
        }
    }

    /// <summary>
    /// Maps the properties of <typeparamref name="T" /> to database columns and provides
    /// compiled setters that assign data reader values to the object's properties.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public class DBObjectMapping<T> : IDBObjectMapping<T>
    {
        /// <summary>
        /// Gets the column mappings for the entity, in property declaration order.
        /// </summary>
        public List<IDBColumnMapping<T>> ColumnMappingList { get; private set; }

        /// <summary>
        /// Gets the compiled setters that assign the data reader values to the object's
        /// properties. The result is cached using the SQL statement text as the key.
        /// </summary>
        /// <param name="sql">The SQL statement being executed.</param>
        /// <param name="reader">The data record providing the column metadata.</param>
        /// <returns>An array of setters, one per mapped column.</returns>
        public Action<T, IDataRecord>[] GetDataReaderSetters(Sql sql, IDataRecord reader)
            => GetDataReaderSettersCached(new ReaderSettersFactoryPara { Sql = sql, Reader = reader });

        /// <summary>
        /// The cached factory that builds the data reader setters.
        /// </summary>
        private CachedFunc<ReaderSettersFactoryPara, Action<T, IDataRecord>[]> GetDataReaderSettersCached;

        /// <summary>
        /// Builds the compiled setters that assign the data reader values to the object's
        /// properties.
        /// </summary>
        /// <param name="para">The SQL statement and data record used to build the setters.</param>
        /// <returns>An array of setters, one per mapped column.</returns>
        /// <exception cref="IndexOutOfRangeException">A mapped column is not found in the data reader.</exception>
        private Action<T, IDataRecord>[] _GetDataReaderSetters(ReaderSettersFactoryPara para)
        {
            var reader = para.Reader;

            Action<T, IDataRecord>[] setters = new Action<T, IDataRecord>[ColumnMappingList.Count];

            int i = 0;
            try
            {
                for (i = 0; i < ColumnMappingList.Count; i++)
                {
                    var colMapping = ColumnMappingList[i];
                    var cName = colMapping.ColumnName;
                    var ordinal = reader.GetOrdinal(cName);
                    var setter = colMapping.GetPropSetterForRecord(reader.GetFieldType(ordinal));
                    if (colMapping.Required)
                    {
                        setters[i] = (o, r) => { setter(o, r, ordinal); };
                    }
                    else
                    {
                        setters[i] = (o, r) =>
                        {
                            if (!r.IsDBNull(ordinal))
                            {
                                setter(o, r, ordinal);
                            }
                        };
                    }
                }
            }
            catch (IndexOutOfRangeException ex)
            {
                throw new IndexOutOfRangeException("Unable to find specified column[" + ColumnMappingList[i].ColumnName + "] in DataReader", ex);
            }

            return setters;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBObjectMapping{T}" /> class by
        /// inspecting the public properties of <typeparamref name="T" /> that are marked with
        /// <see cref="DBColumnAttribute" />.
        /// </summary>
        /// <param name="cachedFuncSvc">The service used to create the cached setter factory.</param>
        public DBObjectMapping(CachedFuncSvc cachedFuncSvc)
        {
            var columnMappingList = new List<IDBColumnMapping<T>>();

            var type = typeof(T);
            var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public);

            foreach (var p in properties)
            {
                if (p.CanWrite && p.CanRead)
                {
                    if (p.GetCustomAttributes(typeof(DBColumnAttribute), true).FirstOrDefault() is DBColumnAttribute dbColAtt)
                    {
                        var colName = string.IsNullOrEmpty(dbColAtt.ColumnName) ? p.Name : dbColAtt.ColumnName;
                        columnMappingList.Add(
                            new DBColumnMapping<T>(
                                p,
                                colName,
                                dbColAtt.Required,
                                dbColAtt.NoInsert,
                                dbColAtt.NoUpdate
                            )
                        );
                    }
                }
            }

            ColumnMappingList = columnMappingList;

            GetDataReaderSettersCached = cachedFuncSvc.Create((Func<ReaderSettersFactoryPara, Action<T, IDataRecord>[]>)_GetDataReaderSetters
                , (para) => new MemoryCacheEntryOptions { Priority = para.Sql.SchemaCachePriority, Size = 1 });
        }
    }
}
