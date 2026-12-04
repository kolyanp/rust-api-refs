using System.Runtime.CompilerServices;

namespace System.Diagnostics.Metrics;

[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
internal struct ListenerSubscription
{
	internal MeterListener Listener { get; }

	internal object State { get; }

	internal ListenerSubscription(MeterListener listener, object state = null)
	{
		Listener = listener;
		State = state;
	}
}
