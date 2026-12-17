using UnityEngine;

public readonly struct QuantizedRange
{
	public readonly float Min;

	public readonly float Max;

	public readonly float Step;

	public readonly int Bits;

	public int MaxIndex => Mathf.RoundToInt((Max - Min) / Step);

	public QuantizedRange(float min, float max, float step, int bits)
	{
		Min = min;
		Max = max;
		Step = step;
		Bits = bits;
	}

	public int ToIndex(float value)
	{
		return Mathf.Clamp(Mathf.FloorToInt((value - Min) / Step + 0.5f), 0, MaxIndex);
	}

	public float FromIndex(int index)
	{
		return Mathf.Round((Min + (float)index * Step) * 10000f) / 10000f;
	}

	public float Snap(float value)
	{
		return FromIndex(ToIndex(value));
	}
}
