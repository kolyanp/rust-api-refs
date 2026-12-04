using System;
using System.Runtime.CompilerServices;
using System.Text;
using MySqlConnector.Protocol.Serialization;
using MySqlConnector.Utilities;

namespace MySqlConnector.Protocol.Payloads;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal readonly struct AuthenticationMethodSwitchRequestPayload
{
	public const byte Signature = 254;

	public string Name { get; }

	public byte[] Data { get; }

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public static AuthenticationMethodSwitchRequestPayload Create(ReadOnlySpan<byte> span)
	{
		ByteArrayReader byteArrayReader = new ByteArrayReader(span);
		byteArrayReader.ReadByte(254);
		string name;
		byte[] data;
		if (span.Length == 1)
		{
			name = "mysql_old_password";
			data = Array.Empty<byte>();
		}
		else
		{
			name = Utility.GetString(Encoding.UTF8, byteArrayReader.ReadNullTerminatedByteString());
			data = byteArrayReader.ReadByteString(byteArrayReader.BytesRemaining).ToArray();
		}
		return new AuthenticationMethodSwitchRequestPayload(name, data);
	}

	private AuthenticationMethodSwitchRequestPayload(string name, byte[] data)
	{
		Name = name;
		Data = data;
	}
}
