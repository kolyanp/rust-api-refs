using System.Buffers.Binary;
using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;

namespace System.Diagnostics;

[_003C8bf9ff9d_002D63f5_002D4d82_002D8a3a_002D3e736b0e265f_003EIsReadOnly]
[SecuritySafeCritical]
internal struct ActivityTraceId : IEquatable<ActivityTraceId>
{
	private readonly string _hexString;

	internal ActivityTraceId(string hexString)
	{
		_hexString = hexString;
	}

	public static ActivityTraceId CreateRandom()
	{
		Span<byte> span = stackalloc byte[16];
		SetToRandomBytes(span);
		return CreateFromBytes(span);
	}

	public static ActivityTraceId CreateFromBytes(ReadOnlySpan<byte> idData)
	{
		if (idData.Length != 16)
		{
			throw new ArgumentOutOfRangeException("idData");
		}
		return new ActivityTraceId(HexConverter.ToString(idData, HexConverter.Casing.Lower));
	}

	public static ActivityTraceId CreateFromUtf8String(ReadOnlySpan<byte> idData)
	{
		return new ActivityTraceId(idData);
	}

	public static ActivityTraceId CreateFromString(ReadOnlySpan<char> idData)
	{
		if (idData.Length != 32 || !IsLowerCaseHexAndNotAllZeros(idData))
		{
			throw new ArgumentOutOfRangeException("idData");
		}
		return new ActivityTraceId(idData.ToString());
	}

	[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(1)]
	public string ToHexString()
	{
		return _hexString ?? "00000000000000000000000000000000";
	}

	[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(1)]
	public override string ToString()
	{
		return ToHexString();
	}

	public static bool operator ==(ActivityTraceId traceId1, ActivityTraceId traceId2)
	{
		return traceId1._hexString == traceId2._hexString;
	}

	public static bool operator !=(ActivityTraceId traceId1, ActivityTraceId traceId2)
	{
		return traceId1._hexString != traceId2._hexString;
	}

	public bool Equals(ActivityTraceId traceId)
	{
		return _hexString == traceId._hexString;
	}

	[_003C327d65d3_002D7fcb_002D4505_002Da626_002Dc4ba1013a8d6_003ENullableContext(2)]
	public override bool Equals([_003Ccb97a7da_002D6682_002D4442_002D91b9_002Dcbc5e4154fce_003ENotNullWhen(true)] object obj)
	{
		if (obj is ActivityTraceId activityTraceId)
		{
			return _hexString == activityTraceId._hexString;
		}
		return false;
	}

	public override int GetHashCode()
	{
		return ToHexString().GetHashCode();
	}

	private ActivityTraceId(ReadOnlySpan<byte> idData)
	{
		if (idData.Length != 32)
		{
			throw new ArgumentOutOfRangeException("idData");
		}
		Span<ulong> span = stackalloc ulong[2];
		if (!Utf8Parser.TryParse(idData.Slice(0, 16), out span[0], out int bytesConsumed, 'x'))
		{
			_hexString = CreateRandom()._hexString;
			return;
		}
		if (!Utf8Parser.TryParse(idData.Slice(16, 16), out span[1], out bytesConsumed, 'x'))
		{
			_hexString = CreateRandom()._hexString;
			return;
		}
		if (BitConverter.IsLittleEndian)
		{
			span[0] = BinaryPrimitives.ReverseEndianness(span[0]);
			span[1] = BinaryPrimitives.ReverseEndianness(span[1]);
		}
		_hexString = HexConverter.ToString(MemoryMarshal.AsBytes(span), HexConverter.Casing.Lower);
	}

	public void CopyTo(Span<byte> destination)
	{
		SetSpanFromHexChars(ToHexString(), destination);
	}

	internal static void SetToRandomBytes(Span<byte> outBytes)
	{
		RandomNumberGenerator current = RandomNumberGenerator.Current;
		Unsafe.WriteUnaligned(ref outBytes[0], current.Next());
		if (outBytes.Length == 16)
		{
			Unsafe.WriteUnaligned(ref outBytes[8], current.Next());
		}
	}

	internal static void SetSpanFromHexChars(ReadOnlySpan<char> charData, Span<byte> outBytes)
	{
		for (int i = 0; i < outBytes.Length; i++)
		{
			outBytes[i] = HexByteFromChars(charData[i * 2], charData[i * 2 + 1]);
		}
	}

	internal static byte HexByteFromChars(char char1, char char2)
	{
		int num = HexConverter.FromLowerChar(char1);
		int num2 = HexConverter.FromLowerChar(char2);
		if ((num | num2) == 255)
		{
			throw new ArgumentOutOfRangeException("idData");
		}
		return (byte)((num << 4) | num2);
	}

	internal static bool IsLowerCaseHexAndNotAllZeros(ReadOnlySpan<char> idData)
	{
		bool result = false;
		for (int i = 0; i < idData.Length; i++)
		{
			char c = idData[i];
			if (!HexConverter.IsHexLowerChar(c))
			{
				return false;
			}
			if (c != '0')
			{
				result = true;
			}
		}
		return result;
	}
}
