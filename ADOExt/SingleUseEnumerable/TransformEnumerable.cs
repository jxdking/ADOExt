using System;
using System.Collections;
using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// An enumerable that applies a transform function to each element of a source enumerable.
    /// </summary>
    /// <typeparam name="T">The type of elements produced by the transform.</typeparam>
    /// <typeparam name="TSource">The type of elements in the source enumerable.</typeparam>
    public class TransformEnumerable<T, TSource> : IEnumerable<T>
    {
        private readonly IEnumerable<TSource> source;
        private readonly Func<TSource, T> transform;

        /// <summary>
        /// Initializes a new instance of the <see cref="TransformEnumerable{T,TSource}" /> class.
        /// </summary>
        /// <param name="source">The source enumerable to transform.</param>
        /// <param name="transform">The function applied to each element.</param>
        public TransformEnumerable(IEnumerable<TSource> source, Func<TSource, T> transform)
        {
            this.source = source;
            this.transform = transform;
        }

        /// <summary>
        /// Returns an enumerator that applies the transform to each element of the source.
        /// </summary>
        /// <returns>An enumerator over the transformed elements.</returns>
        public IEnumerator<T> GetEnumerator()
        {
            return new TransformEnumerator<T, TSource>(source.GetEnumerator(), transform);
        }

        /// <summary>
        /// Returns an enumerator that applies the transform to each element of the source.
        /// </summary>
        /// <returns>An enumerator over the transformed elements.</returns>
        IEnumerator IEnumerable.GetEnumerator()
        {
            return new TransformEnumerator<T, TSource>(source.GetEnumerator(), transform);
        }
    }

    /// <summary>
    /// Provides extension methods for transforming each element of an enumerable.
    /// </summary>
    public static class TransformEnumerableExt
    {
        /// <summary>
        /// Applies a transform function to each element of the enumerable.
        /// </summary>
        /// <typeparam name="T">The type of elements produced by the transform.</typeparam>
        /// <typeparam name="TSource">The type of elements in the source enumerable.</typeparam>
        /// <param name="source">The source enumerable to transform.</param>
        /// <param name="transform">The function applied to each element.</param>
        /// <returns>An enumerable of the transformed elements.</returns>
        public static IEnumerable<T> Transform<T, TSource>(this IEnumerable<TSource> source, Func<TSource, T> transform)
        {
            return new TransformEnumerable<T, TSource>(source, transform);
        }
    }
}
