using System;
using System.Collections;
using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// An enumerator that applies a transform function to each element of a source enumerator.
    /// </summary>
    /// <typeparam name="T">The type of elements produced by the transform.</typeparam>
    /// <typeparam name="TSource">The type of elements in the source enumerator.</typeparam>
    public class TransformEnumerator<T, TSource> : IEnumerator<T>
    {
        private readonly IEnumerator<TSource> source;
        private readonly Func<TSource, T> transform;

        /// <summary>
        /// Initializes a new instance of the <see cref="TransformEnumerator{T,TSource}" /> class.
        /// </summary>
        /// <param name="source">The source enumerator to transform.</param>
        /// <param name="transform">The function applied to each element.</param>
        public TransformEnumerator(IEnumerator<TSource> source, Func<TSource, T> transform)
        {
            this.source = source;
            this.transform = transform;
        }

        /// <summary>
        /// Gets the current element, transformed by the transform function.
        /// </summary>
        public T Current => transform(source.Current);

        /// <summary>
        /// Gets the current element, transformed by the transform function.
        /// </summary>
        object IEnumerator.Current => transform(source.Current);

        /// <summary>
        /// Disposes the source enumerator.
        /// </summary>
        public void Dispose()
        {
            source.Dispose();
        }

        /// <summary>
        /// Advances the source enumerator to the next element.
        /// </summary>
        /// <returns><see langword="true" /> if the enumerator was successfully advanced; <see langword="false" /> if the enumerator passed the end of the collection.</returns>
        public bool MoveNext()
        {
            return source.MoveNext();
        }

        /// <summary>
        /// Resets the enumerator. Not supported.
        /// </summary>
        /// <exception cref="NotSupportedException">Always thrown.</exception>
        public void Reset()
        {
            throw new NotSupportedException();
        }
    }
}
