using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Diagnostics.Metrics;

internal delegate void MeasurementCallback<T>([_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(1)] Instrument instrument, T measurement, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(new byte[] { 0, 0, 1, 2 })] ReadOnlySpan<KeyValuePair<string, object>> tags, [_003C2035636c_002D060d_002D41f0_002Db705_002D332d5861985d_003ENullable(2)] object state) where T : struct;
