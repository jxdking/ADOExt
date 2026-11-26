namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Extends <see cref="DBColumnMapping{T}" /> with the database metadata of the column,
    /// such as the table name, data type, length, precision, scale, and primary key flag.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public class DBTableColumnMapping<T> : DBColumnMapping<T>, IDBTableColumnMapping<T>
    {
        /// <summary>
        /// Gets or sets the name of the database table that contains the column.
        /// </summary>
        public string TableName { get; protected set; }
        /// <summary>
        /// Gets or sets the database data type of the column.
        /// </summary>
        public string DataType { get; protected set; }
        /// <summary>
        /// Gets or sets the maximum character length of the column, if applicable.
        /// </summary>
        public int? CharLength { get; protected set; }
        /// <summary>
        /// Gets or sets the numeric precision of the column, if applicable.
        /// </summary>
        public int? DataPrecision { get; protected set; }
        /// <summary>
        /// Gets or sets the numeric scale of the column, if applicable.
        /// </summary>
        public int? DataScale { get; protected set; }
        /// <summary>
        /// Gets or sets a value indicating whether the column is part of the primary key.
        /// </summary>
        public bool PK { get; protected set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBTableColumnMapping{T}" /> class by
        /// combining the object mapping with the database metadata of the column.
        /// </summary>
        /// <param name="mapping">The object mapping for the column.</param>
        /// <param name="metadata">The database metadata for the column.</param>
        public DBTableColumnMapping(IDBColumnMapping<T> mapping, DBTableMetadata metadata)
        {
            DbType = mapping.DbType;
            ColumnName = mapping.ColumnName;
            NoInsert = mapping.NoInsert;
            NoUpdate = mapping.NoUpdate;
            Required = mapping.Required;
            ObjectProperty = mapping.ObjectProperty;
            PropertyGetter = mapping.PropertyGetter;
            PropertySetter = mapping.PropertySetter;

            ColumnName = metadata.COLUMN_NAME;
            TableName = metadata.TABLE_NAME;
            DataType = metadata.DATA_TYPE;
            CharLength = metadata.CHAR_LENGTH;
            DataPrecision = metadata.DATA_PRECISION;
            DataScale = metadata.DATA_SCALE;
            Required = Required || metadata.NULLABLE == "N";
            PK = metadata.PK == "Y";
        }
    }
}