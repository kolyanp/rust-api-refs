using System.Runtime.CompilerServices;
using MySqlConnector.Protocol.Serialization;

namespace MySqlConnector.Protocol.Payloads;

internal static class InitDatabasePayload
{
	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public static PayloadData Create(string databaseName)
	{
		ByteBufferWriter byteBufferWriter = new ByteBufferWriter();
		byteBufferWriter.Write((byte)2);
		byteBufferWriter.Write(databaseName);
		return byteBufferWriter.ToPayloadData();
	}
}
