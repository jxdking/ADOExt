namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Marks a property as mapped to a database column and configures how the column is
    /// used in insert and update operations.
    /// </summary>
    public class DBColumnAttribute : System.Attribute
    {
        /// <summary>
        /// Gets or sets the name of the database column. When null or empty, the property
        /// name is used.
        /// </summary>
        public string ColumnName { get; set; }
        /// <summary>
        /// Gets or sets a value indicating whether the column is excluded from insert
        /// statements.
        /// </summary>
        public bool NoInsert { get; set; }
        /// <summary>
        /// Gets or sets a value indicating whether the column is excluded from update
        /// statements.
        /// </summary>
        public bool NoUpdate { get; set; }
        /// <summary>
        /// Gets or sets a value indicating whether the column is required. Value type
        /// columns are always required.
        /// </summary>
        public bool Required { get; set; }
    }
}