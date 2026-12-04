using System;
using System.Runtime.CompilerServices;
using System.Text;
using MySqlConnector.Protocol.Serialization;
using MySqlConnector.Utilities;

namespace MySqlConnector.Protocol.Payloads;

[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
internal sealed class InitialHandshakePayload
{
	private const byte c_protocolVersion = 10;

	public ProtocolCapabilities ProtocolCapabilities { get; }

	public byte[] ServerVersion { get; }

	public int ConnectionId { get; }

	public byte[] AuthPluginData { get; }

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	public string AuthPluginName
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(2)]
		get;
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)]
	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public static InitialHandshakePayload Create(ReadOnlySpan<byte> span)
	{
		ByteArrayReader byteArrayReader = new ByteArrayReader(span);
		byteArrayReader.ReadByte(10);
		ReadOnlySpan<byte> readOnlySpan = byteArrayReader.ReadNullTerminatedByteString();
		int connectionId = byteArrayReader.ReadInt32();
		byte[] array = null;
		ReadOnlySpan<byte> readOnlySpan2 = byteArrayReader.ReadByteString(8);
		string authPluginName = null;
		byteArrayReader.ReadByte(0);
		ProtocolCapabilities protocolCapabilities = (ProtocolCapabilities)byteArrayReader.ReadUInt16();
		if (byteArrayReader.BytesRemaining > 0)
		{
			byteArrayReader.ReadByte();
			_ = (ushort)byteArrayReader.ReadInt16();
			ushort num = byteArrayReader.ReadUInt16();
			protocolCapabilities = (ProtocolCapabilities)((ulong)protocolCapabilities | ((ulong)num << 16));
			byte b = byteArrayReader.ReadByte();
			byteArrayReader.Offset += 6;
			long num2 = byteArrayReader.ReadInt32();
			if ((protocolCapabilities & ProtocolCapabilities.LongPassword) == ProtocolCapabilities.None)
			{
				protocolCapabilities = (ProtocolCapabilities)((ulong)protocolCapabilities | (ulong)(num2 << 32));
			}
			if ((protocolCapabilities & ProtocolCapabilities.SecureConnection) != ProtocolCapabilities.None)
			{
				ReadOnlySpan<byte> readOnlySpan3 = byteArrayReader.ReadByteString(Math.Max(13, b - 8));
				array = new byte[readOnlySpan2.Length + readOnlySpan3.Length];
				readOnlySpan2.CopyTo(array);
				readOnlySpan3.CopyTo(MemoryExtensions.AsSpan(array, readOnlySpan2.Length));
			}
			if ((protocolCapabilities & ProtocolCapabilities.PluginAuth) != ProtocolCapabilities.None)
			{
				authPluginName = Utility.GetString(Encoding.UTF8, byteArrayReader.ReadNullOrEofTerminatedByteString());
			}
		}
		if (array == null)
		{
			array = readOnlySpan2.ToArray();
		}
		if (byteArrayReader.BytesRemaining != 0)
		{
			throw new FormatException("Extra bytes at end of payload.");
		}
		return new InitialHandshakePayload(protocolCapabilities, readOnlySpan.ToArray(), connectionId, array, authPluginName);
	}

	private InitialHandshakePayload(ProtocolCapabilities protocolCapabilities, byte[] serverVersion, int connectionId, byte[] authPluginData, [_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] string authPluginName)
	{
		ProtocolCapabilities = protocolCapabilities;
		ServerVersion = serverVersion;
		ConnectionId = connectionId;
		AuthPluginData = authPluginData;
		AuthPluginName = authPluginName;
	}
}
