using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct DualContourCellJob : IJobParallelFor
{
	private struct CornerCache
	{
		public float3x4 LowerGradients;

		public float3x4 UpperGradients;

		public float4 LowerCurvatures;

		public float4 UpperCurvatures;

		public int Known;
	}

	private const float MassPointBias = 0.05f;

	[ReadOnly]
	[NativeDisableContainerSafetyRestriction]
	public QuantizedFloatData3DArray sampler;

	public int3 cells;

	public float iso;

	public float3 vertexOffset;

	public float scale;

	public bool withCurvature;

	public Writer cellVertices;

	public Writer quads;

	[NativeDisableParallelForRestriction]
	public NativeArray<int> vertexStart;

	[NativeDisableParallelForRestriction]
	public NativeArray<int> quadStart;

	public void Execute(int z)
	{
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		cellVertices.BeginForEachIndex(z);
		quads.BeginForEachIndex(z);
		int width = sampler.Width;
		int widthHeight = sampler.WidthHeight;
		int x = cells.x;
		int num = cells.x * cells.y;
		int num2 = (int)math.ceil(iso);
		NativeArray<byte> flatArray = sampler.FlatArray;
		int num3 = 0;
		int num4 = 0;
		for (int i = 0; i < cells.y; i++)
		{
			int num5 = i * width + z * widthHeight;
			int num6 = i * x + z * num;
			int num7 = 0;
			while (num7 < cells.x)
			{
				int num8 = ((flatArray[num5] < num2) ? 1 : 0) | ((flatArray[num5 + 1] < num2) ? 2 : 0) | ((flatArray[num5 + 1 + widthHeight] < num2) ? 4 : 0) | ((flatArray[num5 + widthHeight] < num2) ? 8 : 0) | ((flatArray[num5 + width] < num2) ? 16 : 0) | ((flatArray[num5 + 1 + width] < num2) ? 32 : 0) | ((flatArray[num5 + 1 + width + widthHeight] < num2) ? 64 : 0) | ((flatArray[num5 + width + widthHeight] < num2) ? 128 : 0);
				if (num8 != 0 && num8 != 255)
				{
					PlaceVertex(new int3(num7, i, z), num5, num6, num8);
					num3++;
					num4 += EmitQuads(num7, i, z, num6, num8, x, num);
				}
				num7++;
				num5++;
				num6++;
			}
		}
		cellVertices.EndForEachIndex();
		quads.EndForEachIndex();
		vertexStart[z + 1] = num3;
		quadStart[z + 1] = num4;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private int EmitQuads(int x, int y, int z, int cell, int mask, int cellRow, int cellSlice)
	{
		bool inside = (mask & 1) != 0;
		int num;
		if (y > 0 && z > 0)
		{
			num = ((((mask ^ (mask >> 1)) & 1) != 0) ? 1 : 0);
			if (num != 0)
			{
				Quad(inside, cell - cellRow - cellSlice, cell - cellSlice, cell, cell - cellRow);
			}
		}
		else
		{
			num = 0;
		}
		bool flag = z > 0 && x > 0 && ((mask ^ (mask >> 4)) & 1) != 0;
		if (flag)
		{
			Quad(inside, cell - cellSlice - 1, cell - 1, cell, cell - cellSlice);
		}
		bool flag2 = x > 0 && y > 0 && ((mask ^ (mask >> 3)) & 1) != 0;
		if (flag2)
		{
			Quad(inside, cell - 1 - cellRow, cell - cellRow, cell, cell - 1);
		}
		return ((num != 0) ? 1 : 0) + (flag ? 1 : 0) + (flag2 ? 1 : 0);
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private void Quad(bool inside, int c0, int c1, int c2, int c3)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		quads.Write<DualContourQuad>(new DualContourQuad
		{
			Cells = (inside ? new int4(c0, c1, c2, c3) : new int4(c0, c3, c2, c1))
		});
	}

	private void PlaceVertex(int3 cube, int origin, int cell, int mask)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_025f: Unknown result type (might be due to invalid IL or missing references)
		//IL_027e: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0272: Unknown result type (might be due to invalid IL or missing references)
		//IL_0284: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_029f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		int width = sampler.Width;
		int widthHeight = sampler.WidthHeight;
		int4 val = new int4(origin, origin + 1, origin + 1 + widthHeight, origin + widthHeight);
		int4 val2 = new int4(origin + width, origin + 1 + width, origin + 1 + width + widthHeight, origin + width + widthHeight);
		CornerCache cache = default;
		float3x3 val3 = float3x3.zero;
		float3 val4 = float3.zero;
		float3 val5 = float3.zero;
		float3 val6 = float3.zero;
		float num = 0f;
		int num2 = 0;
		int num3 = MarchingCubeLookup.edgeTable[mask];
		while (num3 != 0)
		{
			int num4 = math.tzcnt(num3);
			num3 &= num3 - 1;
			int num5 = MarchingCubeLookup.cornerIndexAFromEdge[num4];
			int num6 = MarchingCubeLookup.cornerIndexBFromEdge[num4];
			int num7 = ((num5 < 4) ? val[num5] : val2[num5 - 4]);
			int num8 = ((num6 < 4) ? val[num6] : val2[num6 - 4]);
			float num9 = (int)sampler.FlatArray[num7];
			float num10 = (int)sampler.FlatArray[num8];
			float num11 = (iso - num9) / (num10 - num9);
			float3 val7 = CornerOffset(num5);
			float3 val8 = CornerOffset(num6);
			float3 val9 = math.lerp(val7, val8, num11);
			Gradient(ref cache, num5, cube + (int3)val7, num7, out var gradient, out var curvature);
			Gradient(ref cache, num6, cube + (int3)val8, num8, out var gradient2, out var curvature2);
			float3 val10 = math.normalizesafe(math.lerp(gradient, gradient2, num11), default(float3));
			val3 += new float3x3(val10 * val10.x, val10 * val10.y, val10 * val10.z);
			val4 += val10 * math.dot(val10, val9);
			val5 += val9;
			val6 += val10;
			num += math.lerp(curvature, curvature2, num11);
			num2++;
		}
		val5 /= (float)num2;
		float3 val11 = math.mul(math.inverse(val3 + float3x3.identity * 0.05f), val4 + val5 * 0.05f);
		float3 val12 = ((math.all(val11 >= -0.01f) && math.all(val11 <= 1.01f)) ? val11 : val5);
		cellVertices.Write<DualContourVertex>(new DualContourVertex
		{
			Cell = cell,
			Vertex = new MarchVertex((float3.op_Implicit(cube) + val12 - vertexOffset) * scale, val6, num / (float)num2)
		});
	}

	private static float3 CornerOffset(int i)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		return i switch
		{
			0 => new float3(0f, 0f, 0f), 
			1 => new float3(1f, 0f, 0f), 
			2 => new float3(1f, 0f, 1f), 
			3 => new float3(0f, 0f, 1f), 
			4 => new float3(0f, 1f, 0f), 
			5 => new float3(1f, 1f, 0f), 
			6 => new float3(1f, 1f, 1f), 
			_ => new float3(0f, 1f, 1f), 
		};
	}

	private void Gradient(ref CornerCache cache, int corner, int3 c, int flatIndex, out float3 gradient, out float curvature)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		if ((cache.Known & (1 << corner)) == 0)
		{
			gradient = SampleGradient(c, flatIndex, out curvature);
			cache.Known |= 1 << corner;
			if (corner < 4)
			{
				cache.LowerGradients[corner] = gradient;
				cache.LowerCurvatures[corner] = curvature;
			}
			else
			{
				cache.UpperGradients[corner - 4] = gradient;
				cache.UpperCurvatures[corner - 4] = curvature;
			}
		}
		else
		{
			gradient = ((corner < 4) ? cache.LowerGradients[corner] : cache.UpperGradients[corner - 4]);
			curvature = ((corner < 4) ? cache.LowerCurvatures[corner] : cache.UpperCurvatures[corner - 4]);
		}
	}

	private float3 SampleGradient(int3 c, int flatIndex, out float curvature)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		float3 result = CentralGradient(c, flatIndex);
		curvature = 0f;
		if (!withCurvature)
		{
			return result;
		}
		int3 val = sampler.Bounds - 1;
		int width = sampler.Width;
		int widthHeight = sampler.WidthHeight;
		int num = ((c.x > 0) ? 1 : 0);
		int num2 = ((c.x < val.x) ? 1 : 0);
		int num3 = ((c.y > 0) ? 1 : 0);
		int num4 = ((c.y < val.y) ? 1 : 0);
		int num5 = ((c.z > 0) ? 1 : 0);
		int num6 = ((c.z < val.z) ? 1 : 0);
		float num7 = (UnitNormal(c + new int3(num2, 0, 0), flatIndex + num2).x - UnitNormal(c - new int3(num, 0, 0), flatIndex - num).x) / (float)math.max(num + num2, 1) + (UnitNormal(c + new int3(0, num4, 0), flatIndex + num4 * width).y - UnitNormal(c - new int3(0, num3, 0), flatIndex - num3 * width).y) / (float)math.max(num3 + num4, 1) + (UnitNormal(c + new int3(0, 0, num6), flatIndex + num6 * widthHeight).z - UnitNormal(c - new int3(0, 0, num5), flatIndex - num5 * widthHeight).z) / (float)math.max(num5 + num6, 1);
		curvature = 0.5f * num7 / scale;
		return result;
	}

	private float3 UnitNormal(int3 c, int flatIndex)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		return math.normalizesafe(CentralGradient(c, flatIndex), default(float3));
	}

	private float3 CentralGradient(int3 c, int flatIndex)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		int3 val = sampler.Bounds - 1;
		int width = sampler.Width;
		int widthHeight = sampler.WidthHeight;
		float num = (int)sampler.FlatArray[(c.x > 0) ? (flatIndex - 1) : flatIndex];
		float num2 = (int)sampler.FlatArray[(c.x < val.x) ? (flatIndex + 1) : flatIndex];
		float num3 = (int)sampler.FlatArray[(c.y > 0) ? (flatIndex - width) : flatIndex];
		float num4 = (int)sampler.FlatArray[(c.y < val.y) ? (flatIndex + width) : flatIndex];
		float num5 = (int)sampler.FlatArray[(c.z > 0) ? (flatIndex - widthHeight) : flatIndex];
		float num6 = (int)sampler.FlatArray[(c.z < val.z) ? (flatIndex + widthHeight) : flatIndex];
		return new float3(num2 - num, num4 - num3, num6 - num5);
	}
}
