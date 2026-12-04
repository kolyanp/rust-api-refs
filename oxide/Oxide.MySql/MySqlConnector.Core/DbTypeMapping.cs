using System;
using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class DbTypeMapping(Type clrType, DbType[] dbTypes, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1, 1 })][field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1, 1 })] Func<object, object> convert = null)
{
	public Type ClrType { get; } = clrType;

	public DbType[] DbTypes { get; } = dbTypes;

	public object DoConversion(object obj)
	{
		if (obj.GetType() == ClrType)
		{
			return obj;
		}
		if (convert != null)
		{
			return convert(obj);
		}
		return Convert.ChangeType(obj, ClrType, CultureInfo.InvariantCulture);
	}
}
