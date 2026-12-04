using System;
using System.Data;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Core;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class CachedParameter
{
	public int Position { get; }

	public ParameterDirection Direction { get; }

	public string Name { get; }

	public MySqlDbType MySqlDbType { get; }

	public int Length { get; }

	public CachedParameter(int ordinalPosition, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string mode, string name, string dataType, bool unsigned, int length)
	{
		Position = ordinalPosition;
		if (Position == 0)
		{
			Direction = ParameterDirection.ReturnValue;
		}
		else if (string.Equals(mode, "in", StringComparison.OrdinalIgnoreCase))
		{
			Direction = ParameterDirection.Input;
		}
		else if (string.Equals(mode, "inout", StringComparison.OrdinalIgnoreCase))
		{
			Direction = ParameterDirection.InputOutput;
		}
		else if (string.Equals(mode, "out", StringComparison.OrdinalIgnoreCase))
		{
			Direction = ParameterDirection.Output;
		}
		Name = name;
		MySqlDbType = TypeMapper.Instance.GetMySqlDbType(dataType, unsigned, length);
		Length = length;
	}
}
