using System;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Represents the metadata of a single column in a database table, as returned by the
    /// column metadata query.
    /// </summary>
    [Serializable]
    public class DBTableMetadata
    {
        /// <summary>
        /// Gets or sets the schema of the table.
        /// </summary>
        [DBColumn]
        public string TABLE_SCHEMA { get; set; }

        /// <summary>
        /// Gets or sets the name of the table.
        /// </summary>
        [DBColumn]
        public string TABLE_NAME { get; set; }

        /// <summary>
        /// Gets or sets the name of the column.
        /// </summary>
        [DBColumn]
        public string COLUMN_NAME { get; set; }

        /// <summary>
        /// Gets or sets the data type of the column.
        /// </summary>
        [DBColumn]
        public string DATA_TYPE { get; set; }

        /// <summary>
        /// Gets or sets the maximum character length of the column, if applicable.
        /// </summary>
        [DBColumn]
        public int? CHAR_LENGTH { get; set; }

        /// <summary>
        /// Gets or sets the numeric precision of the column, if applicable.
        /// </summary>
        [DBColumn]
        public int? DATA_PRECISION { get; set; }

        /// <summary>
        /// Gets or sets the numeric scale of the column, if applicable.
        /// </summary>
        [DBColumn]
        public int? DATA_SCALE { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the column is nullable ('Y' or 'N').
        /// </summary>
        [DBColumn]
        public string NULLABLE { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the column is part of the primary key
        /// ('Y' or 'N').
        /// </summary>
        [DBColumn]
        public string PK { get; set; }
    }
}