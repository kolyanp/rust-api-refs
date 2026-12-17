using System;
using UnityEngine;

public struct CrosshairShape : IEquatable<CrosshairShape>
{
	public bool ArmRight;

	public bool ArmLeft;

	public bool ArmTop;

	public bool ArmBottom;

	public bool Rotate45;

	public bool Ring;

	public CrosshairDotShape DotShape;

	public float DotSize;

	public float LineThickness;

	public float LineLength;

	public float LineGap;

	public Color FillColor;

	public float Outline;

	public Color OutlineColor;

	public float ArmFade;

	public float ArmFadeCurve;

	public Vector2 ShadowOffset;

	public float ShadowSoftness;

	public float ShadowOpacity;

	public bool HasLines
	{
		get
		{
			if (!ArmRight && !ArmLeft && !ArmTop && !ArmBottom)
			{
				return Ring;
			}
			return true;
		}
	}

	public bool Equals(CrosshairShape other)
	{
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		if (ArmRight == other.ArmRight && ArmLeft == other.ArmLeft && ArmTop == other.ArmTop && ArmBottom == other.ArmBottom && Rotate45 == other.Rotate45 && Ring == other.Ring && DotShape == other.DotShape && DotSize == other.DotSize && LineThickness == other.LineThickness && LineLength == other.LineLength && LineGap == other.LineGap && FillColor == other.FillColor && Outline == other.Outline && OutlineColor == other.OutlineColor && ArmFade == other.ArmFade && ArmFadeCurve == other.ArmFadeCurve && ShadowOffset == other.ShadowOffset && ShadowSoftness == other.ShadowSoftness)
		{
			return ShadowOpacity == other.ShadowOpacity;
		}
		return false;
	}

	public override bool Equals(object obj)
	{
		if (obj is CrosshairShape other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		return HashCode.Combine<float, float, float, float, Color, float, int>(DotSize, LineThickness, LineLength, LineGap, FillColor, Outline, (int)DotShape);
	}

	public static CrosshairShape From(in CrosshairSettings settings)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		Color fillColor = Color32.op_Implicit(settings.Color);
		fillColor.a = settings.Opacity;
		Color outlineColor = Color32.op_Implicit(settings.OutlineColor);
		outlineColor.a = settings.OutlineOpacity;
		return new CrosshairShape
		{
			ArmRight = settings.HasSideArms,
			ArmLeft = settings.HasSideArms,
			ArmTop = settings.HasTopArm,
			ArmBottom = settings.HasSideArms,
			Rotate45 = (settings.Style == CrosshairStyle.X),
			Ring = settings.HasRing,
			DotShape = settings.DotShape,
			DotSize = settings.DotSize,
			LineThickness = settings.LineThickness,
			LineLength = settings.LineLength,
			LineGap = settings.LineGap,
			FillColor = fillColor,
			Outline = (settings.Outline ? settings.OutlineThickness : 0f),
			OutlineColor = outlineColor
		};
	}
}
