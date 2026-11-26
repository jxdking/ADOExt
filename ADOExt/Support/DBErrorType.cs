namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Defines the categories of database errors that can be recognized by the library.
    /// </summary>
    public enum DBErrorType
    {
        /// <summary>The operation timed out.</summary>
        TIMEOUT,
        /// <summary>A unique constraint was violated.</summary>
        UNIQUE_VIOLATION,
        /// <summary>The query returned more rows than expected.</summary>
        TOO_MANY_ROWS,
        /// <summary>No data was found.</summary>
        NO_DATA_FOUND,
        /// <summary>The error type is not defined. This is the default value.</summary>
        UNDEFINED = 0
    }
}