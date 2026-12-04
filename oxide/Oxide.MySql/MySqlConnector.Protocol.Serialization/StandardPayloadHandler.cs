using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MySqlConnector.Utilities;

namespace MySqlConnector.Protocol.Serialization;

internal sealed class StandardPayloadHandler : IPayloadHandler, IDisposable
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	private readonly Func<int> m_getNextSequenceNumber;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private IByteHandler m_byteHandler;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private BufferedByteReader m_bufferedByteReader;

	private byte m_sequenceNumber;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	public IByteHandler ByteHandler
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get
		{
			if (m_byteHandler == null)
			{
				throw new ObjectDisposedException("StandardPayloadHandler");
			}
			return m_byteHandler;
		}
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		set
		{
			IByteHandler byteHandler = m_byteHandler;
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			m_byteHandler = value;
			byteHandler?.Dispose();
			m_bufferedByteReader = new BufferedByteReader();
		}
	}

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public StandardPayloadHandler(IByteHandler byteHandler)
	{
		ByteHandler = byteHandler;
		m_getNextSequenceNumber = () => m_sequenceNumber++;
	}

	public void Dispose()
	{
		m_bufferedByteReader = null;
		Utility.Dispose(ref m_byteHandler);
	}

	public void StartNewConversation()
	{
		m_sequenceNumber = 0;
	}

	public void SetNextSequenceNumber(int sequenceNumber)
	{
		m_sequenceNumber = (byte)sequenceNumber;
	}

	public ValueTask<ArraySegment<byte>> ReadPayloadAsync([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] ArraySegmentHolder<byte> cache, ProtocolErrorBehavior protocolErrorBehavior, IOBehavior ioBehavior)
	{
		return ProtocolUtility.ReadPayloadAsync(m_bufferedByteReader, m_byteHandler, m_getNextSequenceNumber, cache, protocolErrorBehavior, ioBehavior);
	}

	public ValueTask WritePayloadAsync(ReadOnlyMemory<byte> payload, IOBehavior ioBehavior)
	{
		return ProtocolUtility.WritePayloadAsync(m_byteHandler, m_getNextSequenceNumber, payload, ioBehavior);
	}
}
