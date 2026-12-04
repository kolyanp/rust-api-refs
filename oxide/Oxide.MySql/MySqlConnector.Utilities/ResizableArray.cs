using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Utilities;

internal sealed class ResizableArray<[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(1)] T>
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	private T[] m_array;

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	public T[] Array
	{
		[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
		get
		{
			return m_array;
		}
	}

	public int Count => m_array?.Length ?? 0;

	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
	public Span<T> AsSpan(int start)
	{
		return MemoryExtensions.AsSpan(m_array, start);
	}

	internal void DoResize(int length)
	{
		if (m_array == null || length > m_array.Length)
		{
			System.Array.Resize(ref m_array, Math.Max(length, Count * 2));
		}
	}
}
