using System.Collections.Generic;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Holds the table mapping for an entity type and precomputes the column groups used
    /// by the table adapter: insert columns, all columns, primary key columns, and set
    /// (update) columns.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public class DBTableAdapterContext<T>
    {
        /// <summary>
        /// The columns included in insert statements (columns not marked <c>NoInsert</c>).
        /// </summary>
        public readonly List<IDBTableColumnMapping<T>> InsertColumnsInfo;
        /// <summary>
        /// All mapped columns of the table.
        /// </summary>
        public readonly List<IDBTableColumnMapping<T>> AllColumnsInfo;
        /// <summary>
        /// The columns that form the primary key.
        /// </summary>
        public readonly List<IDBTableColumnMapping<T>> PkColumnsInfo;
        /// <summary>
        /// The columns included in update statements (non-primary-key columns not marked
        /// <c>NoUpdate</c>).
        /// </summary>
        public readonly List<IDBTableColumnMapping<T>> SetColumnsInfo;

        /// <summary>
        /// The table mapping for the entity type.
        /// </summary>
        public IDBTableMapping<T> Mapping = null;

        /// <summary>
        /// Initializes a new instance of the <see cref="DBTableAdapterContext{T}" /> class and
        /// precomputes the column groups from the table mapping.
        /// </summary>
        /// <param name="mapping">The table mapping for the entity type.</param>
        public DBTableAdapterContext(IDBTableMapping<T> mapping)
        {
            Mapping = mapping;

            var allColumnsInfo = new List<IDBTableColumnMapping<T>>();
            var pkColumnsInfo = new List<IDBTableColumnMapping<T>>();
            var insertColumnsInfo = new List<IDBTableColumnMapping<T>>();
            var setColumnsInfo = new List<IDBTableColumnMapping<T>>();
        
            for (int i = 0; i < mapping.ColumnMappingList.Count; i++)
            {
                var c = mapping.ColumnMappingList[i];
                if (!c.NoInsert)
                {
                    insertColumnsInfo.Add(c);
                }
                allColumnsInfo.Add(c);
                if (c.PK)
                {
                    pkColumnsInfo.Add(c);
                }
                else if (!c.NoUpdate)
                {
                    setColumnsInfo.Add(c);
                }
            }

            AllColumnsInfo = allColumnsInfo;
            PkColumnsInfo = pkColumnsInfo;
            InsertColumnsInfo = insertColumnsInfo;
            SetColumnsInfo = setColumnsInfo;
        }
    }
}
