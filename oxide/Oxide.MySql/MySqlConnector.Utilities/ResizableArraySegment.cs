using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Utilities;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal readonly struct ResizableArraySegment<T>(ResizableArray<T> array, int offset, int count)
{
	public ResizableArray<T> Array { get; } = array;

	public int Offset { get; } = offset;

	public int Count { get; } = count;

	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
	public static implicit operator ReadOnlySpan<T>([_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })] ResizableArraySegment<T> segment)
	{
		return new ReadOnlySpan<T>(segment.Array.Array, segment.Offset, segment.Count);
	}
}
