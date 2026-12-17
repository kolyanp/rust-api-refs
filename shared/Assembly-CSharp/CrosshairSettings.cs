using UnityEngine;

public struct CrosshairSettings
{
	public const CrosshairStyle MaxStyle = CrosshairStyle.CircleCross;

	public const CrosshairDotShape MaxDotShape = CrosshairDotShape.TriangleDown;

	public static readonly QuantizedRange DynamicSpacingScaleRange = new QuantizedRange(0f, 1.875f, 0.125f, 4);

	public static readonly QuantizedRange LineThicknessRange = new QuantizedRange(0.25f, 32f, 0.25f, 7);

	public static readonly QuantizedRange LineLengthRange = new QuantizedRange(0.25f, 32f, 0.25f, 7);

	public static readonly QuantizedRange LineGapRange = new QuantizedRange(-16f, 50f, 0.25f, 9);

	public static readonly QuantizedRange DotSizeRange = new QuantizedRange(0f, 15f, 0.25f, 6);

	public static readonly QuantizedRange OpacityRange = new QuantizedRange(0f, 1f, 0.05f, 5);

	public static readonly QuantizedRange OutlineThicknessRange = new QuantizedRange(0.25f, 4f, 0.25f, 4);

	public bool DynamicVisibility;

	public bool DynamicSpacing;

	public float DynamicSpacingScale;

	public CrosshairStyle Style;

	public CrosshairDotShape DotShape;

	public float LineThickness;

	public float LineLength;

	public float LineGap;

	public float DotSize;

	public Color32 Color;

	public float Opacity;

	public bool Outline;

	public float OutlineThickness;

	public Color32 OutlineColor;

	public float OutlineOpacity;

	public static readonly Color32[] Palette = new Color32[72]
	{
		Hex(16777215),
		Hex(65280),
		Hex(255),
		Hex(16711680),
		Hex(16771844),
		Hex(16711935),
		Hex(65535),
		Hex(0),
		Hex(0),
		Hex(7566195),
		Hex(12566463),
		Hex(16777215),
		Hex(3350804),
		Hex(6701353),
		Hex(16745779),
		Hex(16757375),
		Hex(3353876),
		Hex(6707753),
		Hex(16766515),
		Hex(16770431),
		Hex(2962196),
		Hex(5924393),
		Hex(14090035),
		Hex(15138687),
		Hex(2175764),
		Hex(4285993),
		Hex(8781619),
		Hex(11796351),
		Hex(1323796),
		Hex(2713129),
		Hex(3407667),
		Hex(8454015),
		Hex(1323809),
		Hex(2713153),
		Hex(3407749),
		Hex(8388530),
		Hex(1323821),
		Hex(2713178),
		Hex(3407830),
		Hex(8388581),
		Hex(1322291),
		Hex(2710118),
		Hex(3397375),
		Hex(8381951),
		Hex(1319219),
		Hex(2703718),
		Hex(3376639),
		Hex(8368895),
		Hex(1315891),
		Hex(2697574),
		Hex(3355647),
		Hex(8421375),
		Hex(2167859),
		Hex(4270438),
		Hex(8729599),
		Hex(11763711),
		Hex(2954291),
		Hex(5908838),
		Hex(14038015),
		Hex(15106047),
		Hex(3347501),
		Hex(6695258),
		Hex(16724950),
		Hex(16744421),
		Hex(3347489),
		Hex(6695233),
		Hex(16724869),
		Hex(16744370),
		Hex(3347476),
		Hex(6695209),
		Hex(16724787),
		Hex(16744319)
	};

	private const float V1VisibleLineFraction = 0.8125f;

	private const float V1DotDiameterPerUnit = 1.96875f;

	private const float V1ArmCentre = 8.5f;

	private const float V1OutlineDistance = 0.5f;

	private const float V1PixelsPerUnitAt1080p = 1.5f;

	public static readonly Color32[] V1FillPalette = new Color32[8]
	{
		Color32.op_Implicit(Color.white),
		Color32.op_Implicit(Color.green),
		Color32.op_Implicit(Color.blue),
		Color32.op_Implicit(Color.red),
		Color32.op_Implicit(Color.yellow),
		Color32.op_Implicit(Color.magenta),
		Color32.op_Implicit(Color.cyan),
		Color32.op_Implicit(Color.black)
	};

	public static readonly Color32[] V1OutlinePalette = new Color32[8]
	{
		Color32.op_Implicit(Color.black),
		Color32.op_Implicit(Color.green),
		Color32.op_Implicit(Color.blue),
		Color32.op_Implicit(Color.red),
		Color32.op_Implicit(Color.yellow),
		Color32.op_Implicit(Color.magenta),
		Color32.op_Implicit(Color.cyan),
		Color32.op_Implicit(Color.white)
	};

	public static CrosshairSettings Default => FromV1(CrosshairSettingsV1.Default, 1f);

	public bool HasTopArm
	{
		get
		{
			CrosshairStyle style = Style;
			return style == CrosshairStyle.Cross || style == CrosshairStyle.X || style == CrosshairStyle.CircleCross;
		}
	}

	public bool HasSideArms
	{
		get
		{
			CrosshairStyle style = Style;
			return style == CrosshairStyle.Cross || style == CrosshairStyle.TShape || style == CrosshairStyle.X || style == CrosshairStyle.CircleCross;
		}
	}

	public bool HasRing
	{
		get
		{
			CrosshairStyle style = Style;
			return style == CrosshairStyle.Circle || style == CrosshairStyle.CircleCross;
		}
	}

	public CrosshairSettings Quantized()
	{
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		CrosshairSettings result = this;
		result.DynamicSpacingScale = DynamicSpacingScaleRange.Snap(DynamicSpacingScale);
		result.Style = (CrosshairStyle)Mathf.Clamp((int)Style, 0, 5);
		result.DotShape = (CrosshairDotShape)Mathf.Clamp((int)DotShape, 0, 3);
		result.LineThickness = LineThicknessRange.Snap(LineThickness);
		result.LineLength = LineLengthRange.Snap(LineLength);
		result.LineGap = LineGapRange.Snap(LineGap);
		result.DotSize = DotSizeRange.Snap(DotSize);
		result.Color = QuantizeColor(Color);
		result.Opacity = OpacityRange.Snap(Opacity);
		result.OutlineThickness = OutlineThicknessRange.Snap(OutlineThickness);
		result.OutlineColor = QuantizeColor(OutlineColor);
		result.OutlineOpacity = OpacityRange.Snap(OutlineOpacity);
		return result;
	}

	public static int PaletteIndex(Color32 color)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		return NearestIndex(Palette, color);
	}

	public static int NearestIndex(Color32[] palette, Color32 color)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		int result = 0;
		int num = int.MaxValue;
		for (int i = 0; i < palette.Length; i++)
		{
			Color32 val = palette[i];
			int num2 = Sqr(val.r - color.r) + Sqr(val.g - color.g) + Sqr(val.b - color.b);
			if (num2 < num)
			{
				result = i;
				num = num2;
			}
		}
		return result;
		static int Sqr(int value)
		{
			return value * value;
		}
	}

	public static Color32 QuantizeColor(Color32 color)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		return Palette[PaletteIndex(color)];
	}

	public static string ColorToHex(Color32 color)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		return $"#{color.r:X2}{color.g:X2}{color.b:X2}";
	}

	public static bool TryParseColor(string text, out Color32 color)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		color = default;
		if (string.IsNullOrWhiteSpace(text))
		{
			return false;
		}
		text = text.Trim();
		Color val = default;
		if (!ColorUtility.TryParseHtmlString(text, ref val) && !ColorUtility.TryParseHtmlString("#" + text, ref val))
		{
			return false;
		}
		color = Color32.op_Implicit(val);
		color.a = byte.MaxValue;
		return true;
	}

	public static CrosshairSettings FromV1(in CrosshairSettingsV1 v1, float uiScale)
	{
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		CrosshairSettings crosshairSettings = new CrosshairSettings
		{
			DynamicVisibility = v1.DynamicVisibility,
			DynamicSpacing = v1.DynamicSpacing,
			DynamicSpacingScale = uiScale,
			Style = (CrosshairStyle)Mathf.Clamp(v1.Style, 0, 2),
			DotShape = CrosshairDotShape.Circle,
			LineThickness = LineThicknessFromV1(v1.Width, uiScale),
			LineLength = LineLengthFromV1(v1.Length, uiScale),
			LineGap = LineGapFromV1(v1.DynamicSpacing ? 1f : V1SpacingToArmScale(v1.Spacing), v1.Length, uiScale),
			DotSize = DotSizeFromV1(v1.DotSize, uiScale),
			Color = V1FillPalette[Mathf.Clamp(v1.Color, 0, V1FillPalette.Length - 1)],
			Opacity = 1f,
			Outline = v1.Outline,
			OutlineThickness = 0.75f * uiScale,
			OutlineColor = V1OutlinePalette[Mathf.Clamp(v1.OutlineColor, 0, V1OutlinePalette.Length - 1)],
			OutlineOpacity = 1f
		};
		return crosshairSettings.Quantized();
	}

	public static float LineThicknessFromV1(float width, float uiScale)
	{
		return width * 0.8125f * 1.5f * uiScale;
	}

	public static float LineLengthFromV1(float length, float uiScale)
	{
		return length * 0.8125f * 1.5f * uiScale;
	}

	public static float DotSizeFromV1(float dotSize, float uiScale)
	{
		return dotSize * 1.96875f * 1.5f * uiScale;
	}

	public static float V1SpacingToArmScale(float spacing)
	{
		return spacing + 0.05f;
	}

	public static float LineGapFromV1(float armScale, float length, float uiScale)
	{
		return (8.5f * armScale - length * 0.8125f * 0.5f) * 1.5f * uiScale;
	}

	private static Color32 Hex(int rgb)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, byte.MaxValue);
	}

	static CrosshairSettings()
	{
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_021d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_0246: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_026a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0289: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_029b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		//IL_031e: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_033d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0342: Unknown result type (might be due to invalid IL or missing references)
		//IL_034f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0354: Unknown result type (might be due to invalid IL or missing references)
		//IL_0361: Unknown result type (might be due to invalid IL or missing references)
		//IL_0366: Unknown result type (might be due to invalid IL or missing references)
		//IL_0373: Unknown result type (might be due to invalid IL or missing references)
		//IL_0378: Unknown result type (might be due to invalid IL or missing references)
		//IL_0385: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0397: Unknown result type (might be due to invalid IL or missing references)
		//IL_039c: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_03df: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0403: Unknown result type (might be due to invalid IL or missing references)
		//IL_0408: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_041a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0427: Unknown result type (might be due to invalid IL or missing references)
		//IL_042c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0439: Unknown result type (might be due to invalid IL or missing references)
		//IL_043e: Unknown result type (might be due to invalid IL or missing references)
		//IL_044b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0450: Unknown result type (might be due to invalid IL or missing references)
		//IL_045d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0462: Unknown result type (might be due to invalid IL or missing references)
		//IL_046f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0474: Unknown result type (might be due to invalid IL or missing references)
		//IL_0481: Unknown result type (might be due to invalid IL or missing references)
		//IL_0486: Unknown result type (might be due to invalid IL or missing references)
		//IL_0493: Unknown result type (might be due to invalid IL or missing references)
		//IL_0498: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_04aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_04db: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0504: Unknown result type (might be due to invalid IL or missing references)
		//IL_0511: Unknown result type (might be due to invalid IL or missing references)
		//IL_0516: Unknown result type (might be due to invalid IL or missing references)
		//IL_0523: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Unknown result type (might be due to invalid IL or missing references)
		//IL_0535: Unknown result type (might be due to invalid IL or missing references)
		//IL_053a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0547: Unknown result type (might be due to invalid IL or missing references)
		//IL_054c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0559: Unknown result type (might be due to invalid IL or missing references)
		//IL_055e: Unknown result type (might be due to invalid IL or missing references)
		//IL_056b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0570: Unknown result type (might be due to invalid IL or missing references)
		//IL_057d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		//IL_058f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0594: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_05cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05db: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0602: Unknown result type (might be due to invalid IL or missing references)
		//IL_0607: Unknown result type (might be due to invalid IL or missing references)
		//IL_060e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0613: Unknown result type (might be due to invalid IL or missing references)
		//IL_0618: Unknown result type (might be due to invalid IL or missing references)
		//IL_061f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0624: Unknown result type (might be due to invalid IL or missing references)
		//IL_0629: Unknown result type (might be due to invalid IL or missing references)
		//IL_0630: Unknown result type (might be due to invalid IL or missing references)
		//IL_0635: Unknown result type (might be due to invalid IL or missing references)
		//IL_063a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0641: Unknown result type (might be due to invalid IL or missing references)
		//IL_0646: Unknown result type (might be due to invalid IL or missing references)
		//IL_064b: Unknown result type (might be due to invalid IL or missing references)
		//IL_065d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0662: Unknown result type (might be due to invalid IL or missing references)
		//IL_0667: Unknown result type (might be due to invalid IL or missing references)
		//IL_066e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0673: Unknown result type (might be due to invalid IL or missing references)
		//IL_0678: Unknown result type (might be due to invalid IL or missing references)
		//IL_067f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0684: Unknown result type (might be due to invalid IL or missing references)
		//IL_0689: Unknown result type (might be due to invalid IL or missing references)
		//IL_0690: Unknown result type (might be due to invalid IL or missing references)
		//IL_0695: Unknown result type (might be due to invalid IL or missing references)
		//IL_069a: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_06a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_06bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_06cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_06de: Unknown result type (might be due to invalid IL or missing references)
	}
}
