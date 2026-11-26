using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace MagicEastern.ADOExt
{
    /// <summary>
    /// Provides extension methods on <see cref="Type" /> for converting a .NET type to its
    /// corresponding <see cref="DbType" />.
    /// </summary>
    public static class TypeExt
    {
        /// <summary>
        /// The mapping from supported .NET types to their corresponding <see cref="DbType" /> values.
        /// </summary>
        private static readonly Dictionary<Type, DbType> DbTypeDic = new Dictionary<Type, DbType>() {
           { typeof(bool?), DbType.Boolean          },
           { typeof(byte?), DbType.Byte             },
           { typeof(DateTime?), DbType.DateTime     },
           { typeof(Decimal?), DbType.Decimal       },
           { typeof(double?), DbType.Double         },
           { typeof(float?), DbType.Double          },
           { typeof(Guid?), DbType.Guid             },
           { typeof(Int16?), DbType.Int16           },
           { typeof(Int32?), DbType.Int32           },
           { typeof(Int64?), DbType.Int64           },
           { typeof(string), DbType.String         },
           { typeof(bool), DbType.Boolean          },
           { typeof(byte), DbType.Byte             },
           { typeof(DateTime), DbType.DateTime     },
           { typeof(Decimal), DbType.Decimal       },
           { typeof(double), DbType.Double         },
           { typeof(float), DbType.Double          },
           { typeof(Guid), DbType.Guid             },
           { typeof(Int16), DbType.Int16           },
           { typeof(Int32), DbType.Int32           },
           { typeof(Int64), DbType.Int64           },
        };
        /// <summary>
        /// Converts the specified .NET type to its corresponding <see cref="DbType" />.
        /// </summary>
        /// <param name="t">The .NET type to convert.</param>
        /// <returns>The corresponding <see cref="DbType" />.</returns>
        /// <exception cref="NotSupportedException">The type is not supported.</exception>
        public static DbType ToDbType(this Type t) {
            if (!DbTypeDic.TryGetValue(t, out DbType res)) {
                throw new NotSupportedException($"Type[{t.FullName}] is not supported.");
            }
            return res;
        }
    }
}
