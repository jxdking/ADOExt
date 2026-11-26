using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// A provider-agnostic implementation of <see cref="IDbDataParameter" /> that carries only
    /// the name, value, and direction of a parameter. It is converted to the native parameter
    /// type of the connection when the command is set up.
    /// </summary>
    public class Parameter : IDbDataParameter
    {
        /// <summary>
        /// Gets or sets the direction of the parameter. The default is <see cref="ParameterDirection.Input" />.
        /// </summary>
        public ParameterDirection Direction { get; set; } = ParameterDirection.Input;
        /// <summary>
        /// Gets or sets the name of the parameter.
        /// </summary>
        public string ParameterName { get; set; }
        /// <summary>
        /// Gets or sets the value of the parameter.
        /// </summary>
        public object Value { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="Parameter" /> class.
        /// </summary>
        public Parameter()
        {

        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Parameter" /> class with the specified
        /// name and value.
        /// </summary>
        /// <param name="name">The name of the parameter.</param>
        /// <param name="val">The value of the parameter.</param>
        public Parameter(string name, object val)
        {
            ParameterName = name;
            Value = val;
        }


        /// <summary>Gets or sets the precision of the parameter. Not supported.</summary>
        public byte Precision { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        /// <summary>Gets or sets the scale of the parameter. Not supported.</summary>
        public byte Scale { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        /// <summary>Gets or sets the maximum size of the data in the parameter. Not supported.</summary>
        public int Size { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        /// <summary>Gets or sets the database type of the parameter. Not supported.</summary>
        public DbType DbType { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        /// <summary>Gets a value indicating whether the parameter can accept null values. Not supported.</summary>
        public bool IsNullable => throw new NotImplementedException();
        /// <summary>Gets or sets the name of the source column mapped to the parameter. Not supported.</summary>
        public string SourceColumn { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        /// <summary>Gets or sets the <see cref="DataRowVersion" /> to use when getting or setting the value of the column. Not supported.</summary>
        public DataRowVersion SourceVersion { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    }
}
