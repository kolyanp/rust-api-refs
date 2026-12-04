using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using MySqlConnector.Protocol.Payloads;

namespace MySqlConnector.ColumnReaders;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class BinaryTimeColumnReader : ColumnReader
{
	public static BinaryTimeColumnReader Instance { get; } = new BinaryTimeColumnReader();

	public override object ReadValue([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)] ReadOnlySpan<byte> data, ColumnDefinitionPayload columnDefinition)
	{
		if (data.Length == 0)
		{
			return TimeSpan.Zero;
		}
		byte b = data[0];
		ref ReadOnlySpan<byte> reference = ref data;
		int num = MemoryMarshal.Read<int>(reference.Slice(1, reference.Length - 1));
		int num2 = data[5];
		int num3 = data[6];
		int num4 = data[7];
		int num5;
		if (data.Length != 8)
		{
			reference = ref data;
			num5 = MemoryMarshal.Read<int>(reference.Slice(8, reference.Length - 8));
		}
		else
		{
			num5 = 0;
		}
		int num6 = num5;
		if (b != 0)
		{
			num = -num;
			num2 = -num2;
			num3 = -num3;
			num4 = -num4;
			num6 = -num6;
		}
		return new TimeSpan(num, num2, num3, num4) + TimeSpan.FromTicks(num6 * 10);
	}
}
