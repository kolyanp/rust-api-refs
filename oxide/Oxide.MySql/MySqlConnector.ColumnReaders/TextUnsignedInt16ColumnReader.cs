using System;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Payloads;

namespace MySqlConnector.ColumnReaders;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class TextUnsignedInt16ColumnReader : ColumnReader
{
	public static TextUnsignedInt16ColumnReader Instance { get; } = new TextUnsignedInt16ColumnReader();

	public override object ReadValue([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)] ReadOnlySpan<byte> data, ColumnDefinitionPayload columnDefinition)
	{
		return DoReadValue(data);
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public override int? TryReadInt32(ReadOnlySpan<byte> data, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] ColumnDefinitionPayload columnDefinition)
	{
		return DoReadValue(data);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	private static ushort DoReadValue(ReadOnlySpan<byte> data)
	{
		if (Utf8Parser.TryParse(data, out ushort value, out int bytesConsumed, '\0') && bytesConsumed == data.Length)
		{
			return value;
		}
		throw new FormatException();
	}
}
