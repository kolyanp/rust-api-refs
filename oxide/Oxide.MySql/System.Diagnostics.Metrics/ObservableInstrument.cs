using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security;

namespace System.Diagnostics.Metrics;

[SecuritySafeCritical]
internal abstract class ObservableInstrument<T> : Instrument where T : struct
{
	public override bool IsObservable => true;

	[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(1)]
	protected ObservableInstrument(Meter meter, string name, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] string unit, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] string description)
		: base(meter, name, unit, description)
	{
		Instrument.ValidateTypeParameter<T>();
	}

	[return: _003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 1, 0, 0 })]
	protected abstract IEnumerable<Measurement<T>> Observe();

	[SecuritySafeCritical]
	internal override void Observe(MeterListener listener)
	{
		object subscriptionState = GetSubscriptionState(listener);
		IEnumerable<Measurement<T>> enumerable = Observe();
		if (enumerable == null)
		{
			return;
		}
		foreach (Measurement<T> item in enumerable)
		{
			listener.NotifyMeasurement(this, item.Value, item.Tags, subscriptionState);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static IEnumerable<Measurement<T>> Observe(object callback)
	{
		if (callback is Func<T> func)
		{
			return new Measurement<T>[1]
			{
				new Measurement<T>(func())
			};
		}
		if (callback is Func<Measurement<T>> func2)
		{
			return new Measurement<T>[1] { func2() };
		}
		if (callback is Func<IEnumerable<Measurement<T>>> func3)
		{
			return func3();
		}
		return null;
	}
}
