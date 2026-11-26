using System;
using System.Linq;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Marks a class as mapped to a database table and specifies the table name and schema.
    /// </summary>
    public class DBTableAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets the name of the database table.
        /// </summary>
        public string TableName { get; set; }
        /// <summary>
        /// Gets or sets the schema of the database table.
        /// </summary>
        public string Schema { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBTableAttribute" /> class.
        /// </summary>
        public DBTableAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBTableAttribute" /> class with the
        /// specified table name.
        /// </summary>
        /// <param name="tableName">The name of the database table.</param>
        public DBTableAttribute(string tableName)
        {
            TableName = tableName;
        }

        /// <summary>
        /// Gets the <see cref="DBTableAttribute" /> applied to the specified type, or
        /// <see langword="null" /> if the type has no such attribute.
        /// </summary>
        /// <param name="type">The type to inspect.</param>
        /// <returns>The table attribute applied to the type, or <see langword="null" />.</returns>
        public static DBTableAttribute GetTableName(Type type)
        {
            DBTableAttribute table = type.GetCustomAttributes(typeof(DBTableAttribute), false).FirstOrDefault() as DBTableAttribute;
            return table;
        }
    }
}