using System;
using System.Runtime.CompilerServices;

namespace MySqlConnector.Protocol.Serialization;

internal sealed class ArraySegmentHolder<[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] T>
{
	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
	[field: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
	public ArraySegment<T> ArraySegment
	{
		[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
		get;
		[param: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
		set;
	}

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
	public T[] Array
	{
		[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 2, 1 })]
		get
		{
			return ArraySegment.Array;
		}
	}

	public int Offset => ArraySegment.Offset;

	public int Count => ArraySegment.Count;

	public void Clear()
	{
		if (ArraySegment.Count > 0)
		{
			ArraySegment = new ArraySegment<T>(ArraySegment.Array, 0, 0);
		}
	}
}
