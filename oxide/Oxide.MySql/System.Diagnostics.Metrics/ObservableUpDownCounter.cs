using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security;

namespace System.Diagnostics.Metrics;

[SecuritySafeCritical]
internal sealed class ObservableUpDownCounter<T> : ObservableInstrument<T> where T : struct
{
	private object _callback;

	internal ObservableUpDownCounter(Meter meter, string name, Func<T> observeValue, string unit, string description)
		: base(meter, name, unit, description)
	{
		_callback = observeValue ?? throw new ArgumentNullException("observeValue");
		Publish();
	}

	internal ObservableUpDownCounter(Meter meter, string name, Func<Measurement<T>> observeValue, string unit, string description)
		: base(meter, name, unit, description)
	{
		_callback = observeValue ?? throw new ArgumentNullException("observeValue");
		Publish();
	}

	internal ObservableUpDownCounter(Meter meter, string name, Func<IEnumerable<Measurement<T>>> observeValues, string unit, string description)
		: base(meter, name, unit, description)
	{
		_callback = observeValues ?? throw new ArgumentNullException("observeValues");
		Publish();
	}

	[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 1, 0, 0 })]
	protected override IEnumerable<Measurement<T>> Observe()
	{
		return ObservableInstrument<T>.Observe(_callback);
	}
}
