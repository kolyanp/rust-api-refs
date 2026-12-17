using System;
using System.Numerics;
using System.Text;
using UnityEngine;

public static class CrosshairCode
{
	private struct BitWriter
	{
		public BigInteger Value;

		private int position;

		public void Write(int value, int bits)
		{
			Value |= new BigInteger(value & ((1 << bits) - 1)) << position;
			position += bits;
		}

		public void Write(bool value)
		{
			Write(value ? 1 : 0, 1);
		}

		public void Write(float value, in QuantizedRange range)
		{
			Write(range.ToIndex(value), range.Bits);
		}
	}

	private struct BitReader(BigInteger value)
	{
		private readonly BigInteger value = value;

		private int position = 0;

		public int Read(int bits)
		{
			int result = (int)((value >> position) & ((1 << bits) - 1));
			position += bits;
			return result;
		}

		public bool ReadBool()
		{
			return Read(1) == 1;
		}

		public bool TryReadColor(out Color32 color)
		{
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			int num = Read(7);
			color = (Color32)((num < CrosshairSettings.Palette.Length) ? CrosshairSettings.Palette[num] : default(Color32));
			return num < CrosshairSettings.Palette.Length;
		}

		public bool TryRead(in QuantizedRange range, out float result)
		{
			int num = Read(range.Bits);
			result = range.FromIndex(num);
			return num <= range.MaxIndex;
		}
	}

	public const string Prefix = "RUST";

	private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

	private const int GroupLength = 5;

	private const int MaxCodeLength = 32;

	private const int VersionBits = 4;

	private const int ColorBits = 7;

	private const int V1 = 1;

	private const int V1Bits = 48;

	private const int V2 = 2;

	private const int V2Bits = 73;

	public static string Encode(in CrosshairSettings settings)
	{
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		CrosshairSettings crosshairSettings = settings.Quantized();
		BitWriter bitWriter = default;
		bitWriter.Write(2, 4);
		bitWriter.Write(crosshairSettings.DynamicVisibility);
		bitWriter.Write(crosshairSettings.DynamicSpacing);
		bitWriter.Write(crosshairSettings.DynamicSpacingScale, in CrosshairSettings.DynamicSpacingScaleRange);
		bitWriter.Write((int)crosshairSettings.Style, 3);
		bitWriter.Write((int)crosshairSettings.DotShape, 2);
		bitWriter.Write(crosshairSettings.LineThickness, in CrosshairSettings.LineThicknessRange);
		bitWriter.Write(crosshairSettings.LineLength, in CrosshairSettings.LineLengthRange);
		bitWriter.Write(crosshairSettings.LineGap, in CrosshairSettings.LineGapRange);
		bitWriter.Write(crosshairSettings.DotSize, in CrosshairSettings.DotSizeRange);
		bitWriter.Write(CrosshairSettings.PaletteIndex(crosshairSettings.Color), 7);
		bitWriter.Write(crosshairSettings.Opacity, in CrosshairSettings.OpacityRange);
		bitWriter.Write(crosshairSettings.Outline);
		bitWriter.Write(crosshairSettings.OutlineThickness, in CrosshairSettings.OutlineThicknessRange);
		bitWriter.Write(CrosshairSettings.PaletteIndex(crosshairSettings.OutlineColor), 7);
		bitWriter.Write(crosshairSettings.OutlineOpacity, in CrosshairSettings.OpacityRange);
		return Format(bitWriter.Value);
	}

	public static bool TryDecode(string code, out CrosshairSettings settings)
	{
		settings = default;
		if (!TryParse(code, out var value))
		{
			return false;
		}
		switch ((int)(value & 15))
		{
		case 1:
			settings = CrosshairSettings.FromV1(ReadV1(value), 1f);
			return true;
		case 2:
			return TryReadV2(value, out settings);
		default:
			return false;
		}
	}

	private static CrosshairSettingsV1 ReadV1(BigInteger value)
	{
		BitReader reader = new BitReader(value & ((BigInteger.One << 48) - 1));
		reader.Read(4);
		return new CrosshairSettingsV1
		{
			DynamicVisibility = reader.ReadBool(),
			DynamicSpacing = reader.ReadBool(),
			Style = Mathf.Clamp(reader.Read(2), 0, 2),
			Color = reader.Read(3),
			Outline = reader.ReadBool(),
			OutlineColor = reader.Read(3),
			DotSize = ReadV1Float(ref reader, 9, 0f, 5f, 500),
			Length = ReadV1Float(ref reader, 8, 1f, 20f, 190),
			Width = ReadV1Float(ref reader, 7, 1f, 8f, 70),
			Spacing = ReadV1Float(ref reader, 9, 0f, 3.5f, 350)
		};
	}

	private static float ReadV1Float(ref BitReader reader, int bits, float min, float max, int steps)
	{
		return Mathf.Clamp(Mathf.Round((min + (float)reader.Read(bits) / (float)steps * (max - min)) * 100f) / 100f, min, max);
	}

	private static bool TryReadV2(BigInteger value, out CrosshairSettings settings)
	{
		settings = default;
		if (value >> 73 != BigInteger.Zero)
		{
			return false;
		}
		BitReader bitReader = new BitReader(value);
		bitReader.Read(4);
		settings.DynamicVisibility = bitReader.ReadBool();
		settings.DynamicSpacing = bitReader.ReadBool();
		bool flag = bitReader.TryRead(in CrosshairSettings.DynamicSpacingScaleRange, out settings.DynamicSpacingScale);
		int num = bitReader.Read(3);
		bool num2 = flag & (num <= 5);
		settings.Style = (CrosshairStyle)num;
		settings.DotShape = (CrosshairDotShape)bitReader.Read(2);
		bool num3 = num2 & bitReader.TryRead(in CrosshairSettings.LineThicknessRange, out settings.LineThickness) & bitReader.TryRead(in CrosshairSettings.LineLengthRange, out settings.LineLength) & bitReader.TryRead(in CrosshairSettings.LineGapRange, out settings.LineGap) & bitReader.TryRead(in CrosshairSettings.DotSizeRange, out settings.DotSize) & bitReader.TryReadColor(out settings.Color) & bitReader.TryRead(in CrosshairSettings.OpacityRange, out settings.Opacity);
		settings.Outline = bitReader.ReadBool();
		return num3 & bitReader.TryRead(in CrosshairSettings.OutlineThicknessRange, out settings.OutlineThickness) & bitReader.TryReadColor(out settings.OutlineColor) & bitReader.TryRead(in CrosshairSettings.OpacityRange, out settings.OutlineOpacity);
	}

	private static string Format(BigInteger value)
	{
		StringBuilder stringBuilder = new StringBuilder();
		while (value > BigInteger.Zero)
		{
			value = BigInteger.DivRem(value, "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".Length, out var remainder);
			stringBuilder.Insert(0, "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz"[(int)remainder]);
		}
		StringBuilder stringBuilder2 = new StringBuilder("RUST");
		for (int i = 0; i < stringBuilder.Length; i += 5)
		{
			stringBuilder2.Append('-');
			stringBuilder2.Append(stringBuilder.ToString(i, Mathf.Min(5, stringBuilder.Length - i)));
		}
		return stringBuilder2.ToString();
	}

	private static bool TryParse(string code, out BigInteger value)
	{
		value = BigInteger.Zero;
		if (string.IsNullOrWhiteSpace(code))
		{
			return false;
		}
		code = code.Trim();
		if (code.StartsWith("RUST", StringComparison.OrdinalIgnoreCase))
		{
			code = code.Substring("RUST".Length);
		}
		int num = 0;
		string text = code;
		foreach (char c in text)
		{
			if (c != '-' && !char.IsWhiteSpace(c))
			{
				int num2 = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".IndexOf(c);
				if (num2 < 0 || ++num > 32)
				{
					return false;
				}
				value = value * "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".Length + num2;
			}
		}
		return num > 0;
	}
}
