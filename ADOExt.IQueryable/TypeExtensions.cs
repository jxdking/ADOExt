using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MagicEastern.ADOExt.IQueryable
{
    /// <summary>
    /// Extension methods for <see cref="Type" /> used by the LINQ-to-SQL query provider.
    /// </summary>
    public static class TypeExtensions
    {
        /// <summary>
        /// Gets the element type of a sequence type (for example <c>IEnumerable&lt;T&gt;</c>),
        /// or the type itself when it is not a generic sequence.
        /// </summary>
        /// <param name="type">The type to inspect, typically the <c>Type</c> of a queryable expression.</param>
        /// <returns>The generic argument of the first <c>IEnumerable&lt;T&gt;</c> implementation found, or <paramref name="type" /> when none is found.</returns>
        public static Type GetSequenceElementType(this Type type)
        {
            var enumerableType = type.GetInterfaces()
                .Concat(new[] { type })
                .FirstOrDefault(t => t.IsGenericType &&
                                      t.GetGenericTypeDefinition() == typeof(IEnumerable<>));

            return enumerableType?.GetGenericArguments()[0] ?? type;
        }
    }
}
