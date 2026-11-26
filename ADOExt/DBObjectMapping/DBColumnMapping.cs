using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Reflection;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Describes the mapping between a property of <typeparamref name="T" /> and a database
    /// column, including compiled getters, setters, and data reader accessors.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    public class DBColumnMapping<T> : IDBColumnMapping<T>
    {
        #region IDBColumnMapping
        /// <summary>
        /// Gets or sets the name of the database column.
        /// </summary>
        public string ColumnName { get; protected set; }
        /// <summary>
        /// Gets or sets a value indicating whether the column is excluded from insert
        /// statements.
        /// </summary>
        public bool NoInsert { get; protected set; }
        /// <summary>
        /// Gets or sets a value indicating whether the column is excluded from update
        /// statements.
        /// </summary>
        public bool NoUpdate { get; protected set; }
        /// <summary>
        /// Gets or sets a value indicating whether the column is required. For value type
        /// columns, this is always <see langword="true" />.
        /// </summary>
        public bool Required { get; protected set; }
        /// <summary>
        /// Gets or sets the property of the entity that is mapped to the column.
        /// </summary>
        public PropertyInfo ObjectProperty { get; protected set; }
        /// <summary>
        /// Gets or sets the database type of the column.
        /// </summary>
        public DbType DbType { get; protected set; }
        /// <summary>
        /// Gets or sets the compiled function that reads the property value from the entity.
        /// </summary>
        public Func<T, object> PropertyGetter { get; protected set; }
        /// <summary>
        /// Gets or sets the compiled action that assigns a value to the property on the entity.
        /// </summary>
        public Action<T, object> PropertySetter { get; protected set; }

        /// <summary>
        /// Caches the compiled data reader setters, keyed by the field type reported by the
        /// data reader.
        /// </summary>
        private readonly ConcurrentDictionary<Type, Action<T, IDataRecord, int>> _CachePropReaderSetters =
            new ConcurrentDictionary<Type, Action<T, IDataRecord, int>>();


        /// <summary>
        /// Gets the compiled setter that reads the column value from a data record and assigns
        /// it to the property.
        /// </summary>
        /// <param name="fieldType">The type returned by the data reader for this column.</param>
        /// <returns>
        /// A setter action that does not handle <see cref="DBNull" />. The caller must check
        /// for <see cref="DBNull" /> before invoking it.
        /// </returns>
        public Action<T, IDataRecord, int> GetPropSetterForRecord(Type fieldType)
        {
            return _CachePropReaderSetters.GetOrAdd(fieldType, _ => CreatePropertyReaderSetter(fieldType));
        }
        #endregion
        /// <summary>
        /// Initializes a new instance of the <see cref="DBColumnMapping{T}" /> class for
        /// inheritance by derived classes.
        /// </summary>
        protected DBColumnMapping()
        {

        }

        /// <summary>
        /// Returns the name of the mapped column.
        /// </summary>
        /// <returns>The name of the mapped column.</returns>
        public override string ToString()
        {
            return ColumnName;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DBColumnMapping{T}" /> class for the
        /// specified property and column.
        /// </summary>
        /// <param name="objectProperty">The property of the entity to map.</param>
        /// <param name="columnName">The name of the database column.</param>
        /// <param name="required">Whether the column is required.</param>
        /// <param name="noInsert">Whether the column is excluded from insert statements.</param>
        /// <param name="noUpdate">Whether the column is excluded from update statements.</param>
        public DBColumnMapping(PropertyInfo objectProperty, string columnName, bool required = false, bool noInsert = false, bool noUpdate = false)
        {
            var t = objectProperty.PropertyType;
            Required = required || Nullable.GetUnderlyingType(t) == null && t.IsValueType;
            ObjectProperty = objectProperty;
            DbType = objectProperty.PropertyType.ToDbType();
            ColumnName = columnName;
            NoInsert = noInsert;
            NoUpdate = noUpdate;
            PropertySetter = CreatePropertyObjectSetter(objectProperty);
            PropertyGetter = CreatePropertyObjectGetter(objectProperty);
        }

        /// <summary>
        /// Builds an assignment expression that assigns <paramref name="valParam" /> to the
        /// specified property on <paramref name="objParam" />.
        /// </summary>
        /// <param name="pi">The property to assign to.</param>
        /// <param name="objParam">The expression representing the entity.</param>
        /// <param name="valParam">The expression representing the value to assign.</param>
        /// <returns>The assignment expression.</returns>
        private BinaryExpression AssignExp(PropertyInfo pi, Expression objParam, Expression valParam)
        {
            var propExp = Expression.Property(objParam, pi);
            var assExp = Expression.Assign(propExp, valParam);
            return assExp;
        }

        /// <summary>
        /// Compiles an action that assigns a value to the specified property on the entity.
        /// </summary>
        /// <param name="pi">The property to assign to.</param>
        /// <returns>A compiled action that assigns the value to the property.</returns>
        protected Action<T, object> CreatePropertyObjectSetter(PropertyInfo pi)
        {
            var pObj = Expression.Parameter(typeof(T), "obj");
            var pVal = Expression.Parameter(typeof(object), "val");
            var castedVal = Expression.Convert(pVal, pi.PropertyType);
            var assign = AssignExp(pi, pObj, castedVal);
            return Expression.Lambda<Action<T, object>>(assign, pObj, pVal).Compile();
        }

        /// <summary>
        /// Compiles a function that reads the value of the specified property from the entity.
        /// </summary>
        /// <param name="pi">The property to read.</param>
        /// <returns>A compiled function that returns the property value.</returns>
        private Func<T, Object> CreatePropertyObjectGetter(PropertyInfo pi)
        {
            var objParam = Expression.Parameter(typeof(T), "obj");
            var propExp = Expression.Property(objParam, pi);
            var getterExp = Expression.Lambda<Func<T, Object>>(Expression.Convert(propExp, typeof(Object)), objParam);
            return getterExp.Compile();
        }

        /// <summary>
        /// Compiles a setter that reads the column value from a data record using the
        /// type-specific getter method and assigns it to the property.
        /// </summary>
        /// <param name="fieldType">The type returned by the data reader for this column.</param>
        /// <returns>
        /// A setter action that does not handle <see cref="DBNull" />. The caller must check
        /// for <see cref="DBNull" /> before invoking it.
        /// </returns>
        /// <exception cref="NotSupportedException">The field type is not supported.</exception>
        private Action<T, IDataRecord, int> CreatePropertyReaderSetter(Type fieldType)
        {
            var pi = this.ObjectProperty;

            var map = new Dictionary<Type, string>()
            {
                { typeof(bool),    "GetBoolean" },
                { typeof(byte),     "GetByte" },
                { typeof(char),     "GetChar" },
                { typeof(DateTime), "GetDateTime" },
                { typeof(Decimal),  "GetDecimal" },
                { typeof(double),   "GetDouble" },
                { typeof(float),    "GetFloat" },
                { typeof(Guid),     "GetGuid" },
                { typeof(Int16),    "GetInt16" },
                { typeof(Int32),    "GetInt32" },
                { typeof(Int64),    "GetInt64" },
                { typeof(string),   "GetString" },
            };

            if (!map.TryGetValue(fieldType, out string funcName))
            {
                throw new NotSupportedException($"The FieldType[{fieldType.FullName}] from IDataReader is not supported. Property[{typeof(T).FullName}.{pi.Name}]");
            }

            var pObj = Expression.Parameter(typeof(T), "obj");
            var pReader = Expression.Parameter(typeof(IDataRecord), "reader");
            var pOrdinary = Expression.Parameter(typeof(int), "ordinary");
            var funGetVal = Expression.Call(pReader, funcName, null, pOrdinary);
            Expression assignProp;
            if (fieldType != pi.PropertyType)
            {
                assignProp = AssignExp(pi, pObj, Expression.Convert(funGetVal, pi.PropertyType));
            }
            else
            {
                assignProp = AssignExp(pi, pObj, funGetVal);
            }
            return Expression.Lambda<Action<T, IDataRecord, int>>(assignProp, pObj, pReader, pOrdinary).Compile();
        }
    }
}
