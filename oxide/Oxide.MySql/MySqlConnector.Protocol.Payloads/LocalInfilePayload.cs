using System;
using System.Runtime.CompilerServices;
using System.Text;
using MySqlConnector.Protocol.Serialization;
using MySqlConnector.Utilities;

namespace MySqlConnector.Protocol.Payloads;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal readonly struct LocalInfilePayload
{
	public const byte Signature = 251;

	public string FileName { get; }

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public static LocalInfilePayload Create(ReadOnlySpan<byte> span)
	{
		ByteArrayReader byteArrayReader = new ByteArrayReader(span);
		byteArrayReader.ReadByte(251);
		return new LocalInfilePayload(Utility.GetString(Encoding.UTF8, byteArrayReader.ReadByteString(byteArrayReader.BytesRemaining)));
	}

	private LocalInfilePayload(string fileName)
	{
		FileName = fileName;
	}
}
