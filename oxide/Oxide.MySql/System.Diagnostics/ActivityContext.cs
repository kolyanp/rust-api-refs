using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Diagnostics;

[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
[_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(0)]
[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
internal struct ActivityContext(ActivityTraceId traceId, ActivitySpanId spanId, ActivityTraceFlags traceFlags, string traceState = null, bool isRemote = false) : IEquatable<ActivityContext>
{
	public ActivityTraceId TraceId { get; } = traceId;

	public ActivitySpanId SpanId { get; } = spanId;

	public ActivityTraceFlags TraceFlags { get; } = traceFlags;

	public string TraceState { get; } = traceState;

	public bool IsRemote { get; } = isRemote;

	public static bool TryParse(string traceParent, string traceState, bool isRemote, out ActivityContext context)
	{
		if (traceParent == null)
		{
			context = default;
			return false;
		}
		return Activity.TryConvertIdToContext(traceParent, traceState, isRemote, out context);
	}

	public static bool TryParse(string traceParent, string traceState, out ActivityContext context)
	{
		return TryParse(traceParent, traceState, isRemote: false, out context);
	}

	[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(1)]
	public static ActivityContext Parse(string traceParent, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] string traceState)
	{
		if (traceParent == null)
		{
			throw new ArgumentNullException("traceParent");
		}
		if (!Activity.TryConvertIdToContext(traceParent, traceState, isRemote: false, out var context))
		{
			throw new ArgumentException(_003C3572766f_002D1b7b_002D4c56_002D8c7b_002D7142a745f2f6_003ESR.InvalidTraceParent);
		}
		return context;
	}

	public bool Equals(ActivityContext value)
	{
		if (SpanId.Equals(value.SpanId) && TraceId.Equals(value.TraceId) && TraceFlags == value.TraceFlags && TraceState == value.TraceState)
		{
			return IsRemote == value.IsRemote;
		}
		return false;
	}

	public override bool Equals([_003Ccb97a7da_002D6682_002D4442_002D91b9_002Dcbc5e4154fce_003ENotNullWhen(true)] object obj)
	{
		if (!(obj is ActivityContext value))
		{
			return false;
		}
		return Equals(value);
	}

	public static bool operator ==(ActivityContext left, ActivityContext right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(ActivityContext left, ActivityContext right)
	{
		return !(left == right);
	}

	public override int GetHashCode()
	{
		if (this == default(ActivityContext))
		{
			return 0;
		}
		int num = 5381;
		num = (num << 5) + num + TraceId.GetHashCode();
		num = (num << 5) + num + SpanId.GetHashCode();
		num = (int)((num << 5) + num + TraceFlags);
		return (num << 5) + num + ((TraceState != null) ? TraceState.GetHashCode() : 0);
	}
}
