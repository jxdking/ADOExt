using System;
using System.Collections;
using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Wraps an enumerable so that it can only be enumerated once. A second attempt to
    /// enumerate throws an <see cref="InvalidOperationException" />.
    /// </summary>
    /// <typeparam name="T">The type of elements in the enumerable.</typeparam>
    public class SingleUseEnumerable<T> : IEnumerable<T>
    {
        private readonly IEnumerable<T> source;
        private bool used = false;

        /// <summary>
        /// Initializes a new instance of the <see cref="SingleUseEnumerable{T}" /> class.
        /// </summary>
        /// <param name="source">The enumerable to wrap.</param>
        public SingleUseEnumerable(IEnumerable<T> source)
        {
            this.source = source;
        }

        /// <summary>
        /// Returns an enumerator for the wrapped enumerable. Throws an exception if the
        /// enumerable has already been enumerated.
        /// </summary>
        /// <returns>An enumerator for the wrapped enumerable.</returns>
        /// <exception cref="InvalidOperationException">The enumerable has already been enumerated.</exception>
        public IEnumerator<T> GetEnumerator()
        {
            if (used)
            {
                throw new InvalidOperationException("Multiple enumeration is not supported.");
            }
            used = true;
            return source.GetEnumerator();
        }

        /// <summary>
        /// Returns an enumerator for the wrapped enumerable. Throws an exception if the
        /// enumerable has already been enumerated.
        /// </summary>
        /// <returns>An enumerator for the wrapped enumerable.</returns>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    /// <summary>
    /// Provides extension methods for wrapping an enumerable so that it can only be
    /// enumerated once.
    /// </summary>
    public static class SingleUseEnumerableExt
    {
        /// <summary>
        /// Wraps the enumerable so that it can only be enumerated once.
        /// </summary>
        /// <typeparam name="T">The type of elements in the enumerable.</typeparam>
        /// <param name="source">The enumerable to wrap.</param>
        /// <returns>A single-use wrapper around the enumerable.</returns>
        public static IEnumerable<T> AsSingleUse<T>(this IEnumerable<T> source)
        {
            return new SingleUseEnumerable<T>(source);
        }
    }
}
