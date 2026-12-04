using System;
using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Serialization;

namespace MySqlConnector.Protocol.Payloads;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal readonly struct AuthenticationMoreDataPayload
{
	public const byte Signature = 1;

	public byte[] Data { get; }

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public static AuthenticationMoreDataPayload Create(ReadOnlySpan<byte> span)
	{
		ByteArrayReader byteArrayReader = new ByteArrayReader(span);
		byteArrayReader.ReadByte(1);
		return new AuthenticationMoreDataPayload(byteArrayReader.ReadByteString(byteArrayReader.BytesRemaining).ToArray());
	}

	private AuthenticationMoreDataPayload(byte[] data)
	{
		Data = data;
	}
}
