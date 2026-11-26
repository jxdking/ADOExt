using System;
using System.Collections.Generic;
using System.Linq;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Maps the properties of <typeparamref name="T" /> to the columns of a database table,
    /// enriched with the database metadata of each column.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public class DBTableMapping<T> : IDBTableMapping<T>
    {
        /// <summary>
        /// Gets the column mappings for the table, in property declaration order.
        /// </summary>
        public List<IDBTableColumnMapping<T>> ColumnMappingList { get; }

        /// <summary>
        /// Gets the name of the database table.
        /// </summary>
        public string TableName { get; }
        /// <summary>
        /// Gets the schema of the database table.
        /// </summary>
        public string Schema { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBTableMapping{T}" /> class by
        /// querying the database for the column metadata of the table.
        /// </summary>
        /// <param name="openConnection">The factory used to open a connection to query the metadata.</param>
        /// <param name="sqlResolver">The SQL resolver used to generate the metadata query.</param>
        /// <param name="mapping">The object mapping for the entity.</param>
        /// <exception cref="InvalidOperationException">The entity type has no <see cref="DBTableAttribute" />.</exception>
        /// <exception cref="ArgumentException">The metadata query returns duplicated column records.</exception>
        /// <exception cref="Exception">A mapped property has no corresponding column, or no metadata was returned.</exception>
        public DBTableMapping(ConnectionFactory openConnection, ISqlResolver sqlResolver, IDBObjectMapping<T> mapping)
        {
            var table = DBTableAttribute.GetTableName(typeof(T));
            if (table == null)
            {
                throw new InvalidOperationException("DBTableAttribute is missing on class " + typeof(T).FullName);
            }
            TableName = table.TableName;
            Schema = table.Schema;

            Sql sql = sqlResolver.ColumnMetaDataFromTable(TableName, Schema);

            using (var conn = openConnection())
            {
                var qry = conn.Query<DBTableMetadata>(sql);

                Dictionary<string, DBTableMetadata> metadatas;
                try
                {
                    metadatas = qry.ToDictionary(i => i.COLUMN_NAME.ToUpper());
                }
                catch (ArgumentException ex)
                {
                    throw new ArgumentException($"Duplicated records found for [table:{TableName}], [schema:{Schema}]. Make sure you have defined the [schema] to avoid ambiguous.", ex);
                }

                ColumnMappingList = mapping.ColumnMappingList
                    .Select(i =>
                    {
                        if (metadatas.TryGetValue(i.ColumnName.ToUpper(), out DBTableMetadata meta))
                        {
                            return (IDBTableColumnMapping<T>)new DBTableColumnMapping<T>(i, meta);
                        }
                        throw new Exception($"Failed to map property:{i.ColumnName} to the table:{table.TableName}.");
                    }).ToList();
            }
            if (ColumnMappingList.Count == 0)
            {
                throw new Exception($"Failed to get metadata information from database, Table[{TableName}], Schema[{Schema}].");
            }
        }
    }
}
