using System;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace Facepunch.MarchingCubes;

[GenerateTestsForBurstCompatibility]
public struct QuantizedFloatData3DArray : IDisposable
{
	public const float MaxValue = 5f;

	public const float InvMaxValue = 0.2f;

	public const float MaxSmoothing = 1.25f;

	public NativeArray<byte> FlatArray;

	public int3 Origin;

	public int3 Bounds;

	private int _widthHeight;

	public int Width => Bounds.x;

	public int Height => Bounds.y;

	public int Depth => Bounds.z;

	public int WidthHeight => _widthHeight;

	public int NumCells => FlatArray.Length;

	public bool IsCreated => FlatArray.IsCreated;

	public float this[int x, int y, int z]
	{
		get
		{
			return Sample(ToIndex(x, y, z));
		}
		set
		{
			FlatArray[ToIndex(x, y, z)] = Compress(value);
		}
	}

	public void Init(int3 origin, int3 bounds, Allocator allocator = (Allocator)4)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		Origin = origin;
		Bounds = bounds;
		_widthHeight = Width * Height;
		FlatArray = new NativeArray<byte>(Bounds.x * Bounds.y * Bounds.z, allocator, (NativeArrayOptions)1);
	}

	public static int3 MipBounds(int3 bounds, int level)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		int num = 1 << level;
		return math.max(int3.op_Implicit(2), (bounds + (num - 1)) / num);
	}

	public void Clear()
	{
		if (FlatArray.IsCreated)
		{
			NativeArrayEx.MemClear(in FlatArray);
		}
	}

	public void ToLocalIntBounds(in Bounds worldFloatBounds, out int3 min, out int3 max)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		min = math.max(int3.op_Implicit(0), (int3)math.floor(float3.op_Implicit(worldFloatBounds.min) - float3.op_Implicit(Origin)));
		max = math.min(Bounds - 1, (int3)math.ceil(float3.op_Implicit(worldFloatBounds.max) - float3.op_Implicit(Origin)));
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int ToIndex(int x, int y, int z)
	{
		return x + y * Width + z * WidthHeight;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public int ToIndex(int3 c)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		return ToIndex(c.x, c.y, c.z);
	}

	public byte GetByte(int x, int y, int z)
	{
		return FlatArray[ToIndex(x, y, z)];
	}

	public void SetByte(int x, int y, int z, byte b)
	{
		FlatArray[ToIndex(x, y, z)] = b;
	}

	public float Sample(int3 p)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		return (int)FlatArray[ToIndex(p.x, p.y, p.z)];
	}

	public float Sample(int flatIndex)
	{
		return (int)FlatArray[flatIndex];
	}

	public float SampleTrilinear(float3 p)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		p = math.clamp(p, float3.op_Implicit(0f), float3.op_Implicit(Bounds - 1));
		int3 val = math.min((int3)math.floor(p), Bounds - 2);
		float3 val2 = p - float3.op_Implicit(val);
		float num = math.lerp((float)(int)GetByte(val.x, val.y, val.z), (float)(int)GetByte(val.x + 1, val.y, val.z), val2.x);
		float num2 = math.lerp((float)(int)GetByte(val.x, val.y + 1, val.z), (float)(int)GetByte(val.x + 1, val.y + 1, val.z), val2.x);
		float num3 = math.lerp((float)(int)GetByte(val.x, val.y, val.z + 1), (float)(int)GetByte(val.x + 1, val.y, val.z + 1), val2.x);
		float num4 = math.lerp((float)(int)GetByte(val.x, val.y + 1, val.z + 1), (float)(int)GetByte(val.x + 1, val.y + 1, val.z + 1), val2.x);
		return math.lerp(math.lerp(num, num2, val2.y), math.lerp(num3, num4, val2.y), val2.z);
	}

	public byte Compress(float f)
	{
		return (byte)Mathf.Clamp((int)((f * 0.2f * 0.5f + 0.5f) * 255f), 0, 255);
	}

	public void Dispose()
	{
		NativeArrayEx.SafeDispose(ref FlatArray);
	}
}
