using System;
using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Payloads;

namespace MySqlConnector.ColumnReaders;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class GuidTimeSwapBinary16ColumnReader : ColumnReader
{
	public static GuidTimeSwapBinary16ColumnReader Instance { get; } = new GuidTimeSwapBinary16ColumnReader();

	public override object ReadValue([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)] ReadOnlySpan<byte> data, ColumnDefinitionPayload columnDefinition)
	{
		return ReadGuid(data);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public static Guid ReadGuid(ReadOnlySpan<byte> data)
	{
		return new Guid(new byte[16]
		{
			data[7],
			data[6],
			data[5],
			data[4],
			data[3],
			data[2],
			data[1],
			data[0],
			data[8],
			data[9],
			data[10],
			data[11],
			data[12],
			data[13],
			data[14],
			data[15]
		});
	}
}
