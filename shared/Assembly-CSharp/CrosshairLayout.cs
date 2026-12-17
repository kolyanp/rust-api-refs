using UnityEngine;

public static class CrosshairLayout
{
	public const float ReferenceScreenHeight = 1080f;

	public static CrosshairMetrics Measure(in CrosshairShape shape, float screenHeight, float spread, float animationScale, bool pixelSnap)
	{
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		float num = screenHeight / 1080f * animationScale;
		CrosshairMetrics result = new CrosshairMetrics
		{
			Thickness = shape.LineThickness * num,
			Length = shape.LineLength * num,
			Gap = (shape.LineGap + spread) * num,
			Dot = shape.DotSize * num,
			Outline = shape.Outline * num
		};
		if (pixelSnap)
		{
			result.Thickness = Mathf.Max(1f, RoundHalfUp(result.Thickness));
			result.Length = Mathf.Max(1f, RoundHalfUp(result.Length));
			result.Gap = RoundHalfUp(result.Gap);
			result.Dot = SnapDot(result.Dot, shape.HasLines, result.Thickness);
			result.Outline = ((shape.Outline > 0f) ? Mathf.Max(1f, RoundHalfUp(result.Outline)) : 0f);
		}
		float num2 = (shape.HasLines ? result.Thickness : result.Dot);
		result.OddCentre = pixelSnap && Mathf.RoundToInt(num2) % 2 == 1;
		if (result.OddCentre)
		{
			result.Gap += 0.5f;
		}
		result.ShadowOffset = shape.ShadowOffset * num;
		result.ShadowSoftness = Mathf.Max(shape.ShadowSoftness * num, 0.01f);
		float num3 = ((shape.ShadowOpacity > 0f) ? (Mathf.Max(Mathf.Abs(result.ShadowOffset.x), Mathf.Abs(result.ShadowOffset.y)) + result.ShadowSoftness * 3f) : 0f);
		result.Reach = Mathf.Max(Mathf.Abs(result.Gap) + result.Length, result.Dot * 0.5f * Mathf.Sqrt(2f)) + result.Thickness + Mathf.Max(result.Outline, num3);
		return result;
	}

	public static Vector2 SnapCentre(Vector2 centre, bool oddCentre)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		if (!oddCentre)
		{
			return new Vector2(RoundHalfUp(centre.x), RoundHalfUp(centre.y));
		}
		return new Vector2(Mathf.Floor(centre.x) + 0.5f, Mathf.Floor(centre.y) + 0.5f);
	}

	public static float RoundHalfUp(float value)
	{
		return Mathf.Floor(value + 0.5f);
	}

	private static float SnapDot(float size, bool hasLines, float thickness)
	{
		if (size <= 0f)
		{
			return 0f;
		}
		float num = Mathf.Max(1f, RoundHalfUp(size));
		if (hasLines && (Mathf.RoundToInt(num) - Mathf.RoundToInt(thickness)) % 2 != 0)
		{
			num += ((size >= num || num <= 1f) ? 1f : (-1f));
		}
		return num;
	}
}
