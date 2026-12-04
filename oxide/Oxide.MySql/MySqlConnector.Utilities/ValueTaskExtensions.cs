using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace MySqlConnector.Utilities;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal static class ValueTaskExtensions
{
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static ValueTask FromException(Exception exception)
	{
		return new ValueTask(Task.FromException(exception));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	[return: _003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(new byte[] { 0, 1 })]
	public static ValueTask<T> FromException<[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)] T>(Exception exception)
	{
		return new ValueTask<T>(Task.FromException<T>(exception));
	}
}
