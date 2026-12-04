using System.Runtime.CompilerServices;

namespace System.Diagnostics.Metrics;

[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
internal struct QuantileValue(double quantile, double value)
{
	public double Quantile { get; } = quantile;

	public double Value { get; } = value;
}
