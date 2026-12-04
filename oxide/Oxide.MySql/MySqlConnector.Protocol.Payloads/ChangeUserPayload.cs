using System;
using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Serialization;

namespace MySqlConnector.Protocol.Payloads;

internal static class ChangeUserPayload
{
	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
	public static PayloadData Create([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] string user, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)] ReadOnlySpan<byte> authResponse, string schemaName, CharacterSet characterSet, byte[] connectionAttributes)
	{
		ByteBufferWriter byteBufferWriter = new ByteBufferWriter();
		byteBufferWriter.Write((byte)17);
		byteBufferWriter.WriteNullTerminatedString(user);
		byteBufferWriter.Write(checked((byte)authResponse.Length));
		byteBufferWriter.Write(authResponse);
		byteBufferWriter.WriteNullTerminatedString(schemaName ?? "");
		byteBufferWriter.Write((byte)characterSet);
		byteBufferWriter.Write((byte)0);
		byteBufferWriter.Write("mysql_native_password\0"u8);
		if (connectionAttributes != null)
		{
			byteBufferWriter.Write(connectionAttributes);
		}
		return byteBufferWriter.ToPayloadData();
	}
}
