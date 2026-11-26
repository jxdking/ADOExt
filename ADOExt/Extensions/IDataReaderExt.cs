using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Provides extension methods on <see cref="IDataReader" /> for enumerating the result set
    /// and mapping its rows to objects.
    /// </summary>
    public static class IDataReaderExt
    {
        /// <summary>
        /// Yields the reader one record at a time. The reader is closed at the end of
        /// enumeration, and the result can only be enumerated once.
        /// </summary>
        /// <param name="reader">The data reader to enumerate.</param>
        /// <returns>An enumerable of the records in the reader.</returns>
        public static IEnumerable<IDataRecord> AsEnumerable(this IDataReader reader)
        {
            return _AsEnumerable(reader).AsSingleUse();
        }

        /// <summary>
        /// Reads the reader until the end, yielding each record, and closes the reader when
        /// enumeration completes.
        /// </summary>
        /// <param name="reader">The data reader to enumerate.</param>
        /// <returns>An enumerable of the records in the reader.</returns>
        private static IEnumerable<IDataRecord> _AsEnumerable(IDataReader reader)
        {
            try
            {
                while (reader.Read())
                {
                    yield return reader;
                }
            }
            finally
            {
                reader.Close();
            }
        }

        /// <summary>
        /// Enumerates the reader and maps each row to a new instance of <typeparamref name="T" />
        /// using the provided setters.
        /// </summary>
        /// <typeparam name="T">The type to map each row to. Must have a parameterless constructor.</typeparam>
        /// <param name="reader">The data reader to enumerate.</param>
        /// <param name="setters">The setters that assign each column value to the object.</param>
        /// <returns>An enumerable of objects mapped from the reader.</returns>
        internal static IEnumerable<T> AsEnumerable<T>(this IDataReader reader, Action<T, IDataRecord>[] setters) where T : new()
        {
            T obj;
            int i = 0;
            try
            {
                return reader.AsEnumerable().Transform(rdr =>
                {
                    obj = new T();
                    for (i = 0; i < setters.Length; i++)
                    {
                        setters[i](obj, rdr);
                    }
                    return obj;
                });
            }
            catch (Exception ex)
            {
                throw new Exception($"Error when parsing {i}(th) Property on Type[{typeof(T).FullName}] from IDataReader!", ex);
            }
        }
    }
}
