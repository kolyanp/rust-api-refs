using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace MySqlConnector;

public sealed class MySqlGeometry
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	private readonly byte[] m_bytes;

	public int SRID => BinaryPrimitives.ReadInt32LittleEndian(m_bytes);

	public ReadOnlySpan<byte> WKB
	{
		get
		{
			ReadOnlySpan<byte> valueSpan = ValueSpan;
			return valueSpan.Slice(4, valueSpan.Length - 4);
		}
	}

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public byte[] Value
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get
		{
			return ValueSpan.ToArray();
		}
	}

	internal ReadOnlySpan<byte> ValueSpan => m_bytes;

	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public static MySqlGeometry FromWkb(int srid, ReadOnlySpan<byte> wkb)
	{
		byte[] array = new byte[wkb.Length + 4];
		BinaryPrimitives.WriteInt32LittleEndian(array, srid);
		Span<byte> span = MemoryExtensions.AsSpan(array);
		wkb.CopyTo(span.Slice(4, span.Length - 4));
		return new MySqlGeometry(array);
	}

	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public static MySqlGeometry FromMySql(ReadOnlySpan<byte> value)
	{
		return new MySqlGeometry(value.ToArray());
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	internal MySqlGeometry(byte[] bytes)
	{
		m_bytes = bytes;
	}
}
