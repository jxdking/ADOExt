namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Extends <see cref="IDBColumnMapping{T}" /> with the database metadata of the column.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public interface IDBTableColumnMapping<T> : IDBColumnMapping<T>
    {
        /// <summary>
        /// Gets the name of the database table that contains the column.
        /// </summary>
        string TableName { get; }
        /// <summary>
        /// Gets the database data type of the column.
        /// </summary>
        string DataType { get; }
        /// <summary>
        /// Gets the maximum character length of the column, if applicable.
        /// </summary>
        int? CharLength { get; }
        /// <summary>
        /// Gets the numeric precision of the column, if applicable.
        /// </summary>
        int? DataPrecision { get; }
        /// <summary>
        /// Gets the numeric scale of the column, if applicable.
        /// </summary>
        int? DataScale { get; }
        /// <summary>
        /// Gets a value indicating whether the column is part of the primary key.
        /// </summary>
        bool PK { get; }
    }


}