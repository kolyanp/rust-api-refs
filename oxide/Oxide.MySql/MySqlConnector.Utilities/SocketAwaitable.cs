using System;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace MySqlConnector.Utilities;

[_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(1)]
[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(0)]
internal sealed class SocketAwaitable : INotifyCompletion
{
	private static readonly Action s_sentinel = () =>
	{
	};

	[_003C9bf16051_002Db60a_002D4f7f_002D97e9_002D794db7e04286_003ENullable(2)]
	private Action m_continuation;

	public bool IsCompleted => WasCompleted;

	internal bool WasCompleted { get; set; }

	internal SocketAsyncEventArgs EventArgs { get; }

	public SocketAwaitable(SocketAsyncEventArgs eventArgs)
	{
		EventArgs = eventArgs ?? throw new ArgumentNullException("eventArgs");
		eventArgs.Completed += [_003Ca60f53a0_002D1bea_002D4611_002D942e_002D99f28c5462c8_003ENullableContext(0)] (object s, SocketAsyncEventArgs e) =>
		{
			(m_continuation ?? Interlocked.CompareExchange(ref m_continuation, s_sentinel, null))?.Invoke();
		};
	}

	public SocketAwaitable GetAwaiter()
	{
		return this;
	}

	public void OnCompleted(Action continuation)
	{
		if (m_continuation == s_sentinel || Interlocked.CompareExchange(ref m_continuation, continuation, null) == s_sentinel)
		{
			Task.Run(continuation);
		}
	}

	public void GetResult()
	{
		if (EventArgs.SocketError != SocketError.Success)
		{
			throw new SocketException((int)EventArgs.SocketError);
		}
	}

	internal void Reset()
	{
		WasCompleted = false;
		m_continuation = null;
	}
}
