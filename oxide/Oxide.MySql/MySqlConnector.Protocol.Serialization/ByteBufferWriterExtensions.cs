using System;
using System.Runtime.CompilerServices;
using System.Text;
using MySqlConnector.Utilities;

namespace MySqlConnector.Protocol.Serialization;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal static class ByteBufferWriterExtensions
{
	public static void WriteLengthEncodedInteger(this ByteBufferWriter writer, ulong value)
	{
		if (value < 65536)
		{
			if (value < 251)
			{
				writer.Write((byte)value);
				return;
			}
			writer.Write((byte)252);
			writer.Write((ushort)value);
		}
		else if (value < 16777216)
		{
			writer.Write((uint)((value << 8) | 0xFD));
		}
		else
		{
			writer.Write((byte)254);
			writer.Write(value);
		}
	}

	public static void WriteLengthEncodedString(this ByteBufferWriter writer, string value)
	{
		writer.WriteLengthEncodedString((ReadOnlySpan<char>)value);
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public static void WriteLengthEncodedString([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] this ByteBufferWriter writer, ReadOnlySpan<char> value)
	{
		int byteCount = Utility.GetByteCount(Encoding.UTF8, value);
		writer.WriteLengthEncodedInteger((ulong)byteCount);
		writer.Write(value);
	}

	public static void WriteLengthEncodedAsciiString(this ByteBufferWriter writer, string value)
	{
		writer.WriteLengthEncodedInteger((ulong)value.Length);
		writer.WriteAscii((ReadOnlySpan<char>)value);
	}

	public static void WriteNullTerminatedString(this ByteBufferWriter writer, string value)
	{
		writer.Write(value);
		writer.Write((byte)0);
	}
}
