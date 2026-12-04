using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Protocol.Serialization;

internal static class SerializationUtility
{
	public static uint ReadUInt32(ReadOnlySpan<byte> span)
	{
		uint num = 0u;
		for (int i = 0; i < span.Length; i++)
		{
			num |= (uint)(span[i] << 8 * i);
		}
		return num;
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public static void WriteUInt32(uint value, byte[] buffer, int offset, int count)
	{
		for (int i = 0; i < count; i++)
		{
			buffer[offset + i] = (byte)(value & 0xFF);
			value >>= 8;
		}
	}
}
