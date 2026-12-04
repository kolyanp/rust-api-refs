using System;
using System.Runtime.CompilerServices;
using System.Text;
using MySqlConnector.Protocol.Serialization;
using MySqlConnector.Utilities;

namespace MySqlConnector.Protocol.Payloads;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal readonly struct ErrorPayload
{
	public const byte Signature = byte.MaxValue;

	public int ErrorCode { get; }

	public string State { get; }

	public string Message { get; }

	public MySqlException ToException()
	{
		return new MySqlException((MySqlErrorCode)ErrorCode, State, Message);
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	public static ErrorPayload Create(ReadOnlySpan<byte> span)
	{
		ByteArrayReader byteArrayReader = new ByteArrayReader(span);
		byteArrayReader.ReadByte(byte.MaxValue);
		ushort errorCode = byteArrayReader.ReadUInt16();
		string text = Utility.GetString(Encoding.ASCII, byteArrayReader.ReadByteString(1));
		string state;
		string message;
		if (text == "#")
		{
			state = Utility.GetString(Encoding.ASCII, byteArrayReader.ReadByteString(5));
			message = Utility.GetString(Encoding.UTF8, byteArrayReader.ReadByteString(span.Length - 9));
		}
		else
		{
			state = "HY000";
			message = text + Utility.GetString(Encoding.UTF8, byteArrayReader.ReadByteString(span.Length - 4));
		}
		return new ErrorPayload(errorCode, state, message);
	}

	private ErrorPayload(int errorCode, string state, string message)
	{
		ErrorCode = errorCode;
		State = state;
		Message = message;
	}
}
