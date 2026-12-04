using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace MySqlConnector.Protocol;

internal readonly struct PayloadData : IDisposable
{
	private readonly bool m_isPooled;

	public ReadOnlyMemory<byte> Memory { get; }

	public ReadOnlySpan<byte> Span => Memory.Span;

	public byte HeaderByte => Span[0];

	[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
	public PayloadData(byte[] data)
	{
		m_isPooled = false;
		Memory = data;
	}

	public PayloadData(ReadOnlyMemory<byte> data, bool isPooled = false)
	{
		Memory = data;
		m_isPooled = isPooled;
	}

	public void Dispose()
	{
		if (m_isPooled && MemoryMarshal.TryGetArray(Memory, out var segment))
		{
			ArrayPool<byte>.Shared.Return(segment.Array);
		}
	}
}
