using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace MySqlConnector.Protocol.Serialization;

internal interface IPayloadHandler : IDisposable
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)]
	IByteHandler ByteHandler
	{
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		get;
		[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
		set;
	}

	void StartNewConversation();

	void SetNextSequenceNumber(int sequenceNumber);

	ValueTask<ArraySegment<byte>> ReadPayloadAsync([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] ArraySegmentHolder<byte> cache, ProtocolErrorBehavior protocolErrorBehavior, IOBehavior ioBehavior);

	ValueTask WritePayloadAsync(ReadOnlyMemory<byte> payload, IOBehavior ioBehavior);
}
