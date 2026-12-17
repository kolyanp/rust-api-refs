using System;
using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace Facepunch.MarchingCubes;

[BurstCompile]
internal static class SDFChunkJobs
{
	[BurstCompile]
	internal struct ClampToCarveLimitsJob : IJob
	{
		public QuantizedFloatData3DArray DataArray;

		[NativeDisableContainerSafetyRestriction]
		public ReadOnly<byte> Protection;

		[NativeDisableContainerSafetyRestriction]
		public ReadOnly<byte> Extent;

		public void Execute()
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			NativeArray<byte> flatArray = DataArray.FlatArray;
			for (int i = 0; i < flatArray.Length; i++)
			{
				byte b = flatArray[i];
				if (b > Protection[i])
				{
					b = Protection[i];
				}
				if (b < Extent[i])
				{
					b = Extent[i];
				}
				flatArray[i] = b;
			}
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct RedistanceSlabsJob : IJobParallelFor
	{
		[ReadOnly]
		public QuantizedFloatData3DArray Source;

		[NativeDisableParallelForRestriction]
		public QuantizedFloatData3DArray DataArray;

		public float Iso;

		public int SlabDepth;

		public int3 WriteMin;

		public int3 WriteMax;

		public int3 ReadMin;

		public int3 ReadMax;

		public void Execute(int slab)
		{
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Unknown result type (might be due to invalid IL or missing references)
			//IL_0083: Unknown result type (might be due to invalid IL or missing references)
			//IL_0099: Unknown result type (might be due to invalid IL or missing references)
			//IL_009e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
			//IL_0100: Unknown result type (might be due to invalid IL or missing references)
			//IL_010f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0126: Unknown result type (might be due to invalid IL or missing references)
			//IL_0127: Unknown result type (might be due to invalid IL or missing references)
			//IL_0129: Unknown result type (might be due to invalid IL or missing references)
			//IL_012b: Unknown result type (might be due to invalid IL or missing references)
			int num = slab * SlabDepth;
			int num2 = math.min(num + SlabDepth, DataArray.Depth) - 1;
			int widthHeight = DataArray.WidthHeight;
			NativeArray<byte>.Copy(Source.FlatArray, num * widthHeight, DataArray.FlatArray, num * widthHeight, (num2 - num + 1) * widthHeight);
			int3 val = new int3(WriteMin.xy, math.max(WriteMin.z, num));
			int3 val2 = new int3(WriteMax.xy, math.min(WriteMax.z, num2));
			if (val.z <= val2.z)
			{
				int num3 = (int)math.ceil(5f) + 1;
				Redistance(min: new int3(ReadMin.xy, math.max(ReadMin.z, val.z - num3)), max: new int3(ReadMax.xy, math.min(ReadMax.z, val2.z + num3)), source: Source, target: DataArray, iso: Iso, writeMin: val, writeMax: val2);
			}
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct CleanupIslandsJob : IJob
	{
		public QuantizedFloatData3DArray DataArray;

		public float Iso;

		public int3 Seed;

		public bool HasSeed;

		public void Execute()
		{
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_013d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0142: Unknown result type (might be due to invalid IL or missing references)
			//IL_0144: Unknown result type (might be due to invalid IL or missing references)
			//IL_014d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0280: Unknown result type (might be due to invalid IL or missing references)
			//IL_028c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
			//IL_017d: Unknown result type (might be due to invalid IL or missing references)
			//IL_015d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0166: Unknown result type (might be due to invalid IL or missing references)
			//IL_016d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0174: Unknown result type (might be due to invalid IL or missing references)
			//IL_0175: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_018d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0196: Unknown result type (might be due to invalid IL or missing references)
			//IL_019d: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_034e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0350: Unknown result type (might be due to invalid IL or missing references)
			//IL_0352: Unknown result type (might be due to invalid IL or missing references)
			//IL_01de: Unknown result type (might be due to invalid IL or missing references)
			//IL_01be: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_036a: Unknown result type (might be due to invalid IL or missing references)
			//IL_036c: Unknown result type (might be due to invalid IL or missing references)
			//IL_020f: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_0206: Unknown result type (might be due to invalid IL or missing references)
			//IL_0207: Unknown result type (might be due to invalid IL or missing references)
			//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
			//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_0240: Unknown result type (might be due to invalid IL or missing references)
			//IL_0220: Unknown result type (might be due to invalid IL or missing references)
			//IL_0227: Unknown result type (might be due to invalid IL or missing references)
			//IL_022e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0237: Unknown result type (might be due to invalid IL or missing references)
			//IL_0238: Unknown result type (might be due to invalid IL or missing references)
			//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_0302: Unknown result type (might be due to invalid IL or missing references)
			//IL_0307: Unknown result type (might be due to invalid IL or missing references)
			//IL_0251: Unknown result type (might be due to invalid IL or missing references)
			//IL_0258: Unknown result type (might be due to invalid IL or missing references)
			//IL_025f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0268: Unknown result type (might be due to invalid IL or missing references)
			//IL_0269: Unknown result type (might be due to invalid IL or missing references)
			//IL_032a: Unknown result type (might be due to invalid IL or missing references)
			//IL_032c: Unknown result type (might be due to invalid IL or missing references)
			//IL_032e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0333: Unknown result type (might be due to invalid IL or missing references)
			//IL_0335: Unknown result type (might be due to invalid IL or missing references)
			//IL_0337: Unknown result type (might be due to invalid IL or missing references)
			//IL_0339: Unknown result type (might be due to invalid IL or missing references)
			//IL_033e: Unknown result type (might be due to invalid IL or missing references)
			int length = DataArray.FlatArray.Length;
			NativeArray<byte> touched = new NativeArray<byte>(length, (Allocator)2, (NativeArrayOptions)1);
			NativeArray<int4> queue = new NativeArray<int4>(length, (Allocator)2, (NativeArrayOptions)0);
			int num = 0;
			int tail = 0;
			int num2 = 1;
			int num3 = DataArray.Width - 2;
			int num4 = 1;
			int num5 = DataArray.Height - 2;
			int num6 = 1;
			int num7 = DataArray.Depth - 2;
			if (HasSeed)
			{
				int num8 = DataArray.ToIndex(Seed);
				touched[num8] = 1;
				queue[tail++] = new int4(Seed.x, Seed.y, Seed.z, num8);
			}
			else
			{
				for (int i = num6; i <= num7; i++)
				{
					for (int j = num2; j <= num3; j++)
					{
						int num9 = DataArray.ToIndex(j, 0, i);
						touched[num9] = 1;
						queue[tail++] = new int4(j, 0, i, num9);
					}
				}
			}
			int width = DataArray.Width;
			int widthHeight = DataArray.WidthHeight;
			while (num < tail)
			{
				int4 val = queue[num++];
				int w = val.w;
				if (val.x > num2)
				{
					TryTouch(w - 1, val.x - 1, val.y, val.z, touched, queue, ref tail);
				}
				if (val.x < num3)
				{
					TryTouch(w + 1, val.x + 1, val.y, val.z, touched, queue, ref tail);
				}
				if (val.y > num4)
				{
					TryTouch(w - width, val.x, val.y - 1, val.z, touched, queue, ref tail);
				}
				if (val.y < num5)
				{
					TryTouch(w + width, val.x, val.y + 1, val.z, touched, queue, ref tail);
				}
				if (val.z > num6)
				{
					TryTouch(w - widthHeight, val.x, val.y, val.z - 1, touched, queue, ref tail);
				}
				if (val.z < num7)
				{
					TryTouch(w + widthHeight, val.x, val.y, val.z + 1, touched, queue, ref tail);
				}
			}
			int3 val2 = new int3(int.MaxValue);
			int3 val3 = new int3(int.MinValue);
			for (int k = 0; k < length; k++)
			{
				if (touched[k] == 0 && !(DataArray.Sample(k) >= Iso))
				{
					int3 val4 = new int3(k % width, k / width % DataArray.Height, k / widthHeight);
					if (!math.any(val4 < new int3(num2, num4, num6)) && !math.any(val4 > new int3(num3, num5, num7)))
					{
						DataArray.FlatArray[k] = byte.MaxValue;
						val2 = math.min(val2, val4);
						val3 = math.max(val3, val4);
					}
				}
			}
			if (math.all(val2 <= val3))
			{
				Redistance(DataArray, Iso, val2, val3);
			}
			queue.Dispose();
			touched.Dispose();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private void TryTouch(int idx, int x, int y, int z, NativeArray<byte> touched, NativeArray<int4> queue, ref int tail)
		{
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			if (touched[idx] == 0)
			{
				touched[idx] = 1;
				if (DataArray.Sample(idx) < Iso)
				{
					queue[tail++] = new int4(x, y, z, idx);
				}
			}
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct AccumulateCensorBoundsJob : IJobParallelForBatch
	{
		[NativeDisableContainerSafetyRestriction]
		public QuantizedFloatData3DArray SrcData;

		public Writer ShapeStream;

		public int SegmentsX;

		public int SegmentsY;

		public int SegmentsZ;

		public float iso;

		public int batchSize;

		public void Execute(int startIndex, int count)
		{
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00da: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
			//IL_0102: Unknown result type (might be due to invalid IL or missing references)
			//IL_0108: Unknown result type (might be due to invalid IL or missing references)
			//IL_010d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0112: Unknown result type (might be due to invalid IL or missing references)
			//IL_0122: Unknown result type (might be due to invalid IL or missing references)
			//IL_012e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0133: Unknown result type (might be due to invalid IL or missing references)
			//IL_0138: Unknown result type (might be due to invalid IL or missing references)
			//IL_013a: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d4: Unknown result type (might be due to invalid IL or missing references)
			//IL_0148: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
			//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
			//IL_0200: Unknown result type (might be due to invalid IL or missing references)
			//IL_0202: Unknown result type (might be due to invalid IL or missing references)
			//IL_0207: Unknown result type (might be due to invalid IL or missing references)
			//IL_0153: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0215: Unknown result type (might be due to invalid IL or missing references)
			//IL_021a: Unknown result type (might be due to invalid IL or missing references)
			//IL_021f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0221: Unknown result type (might be due to invalid IL or missing references)
			//IL_0226: Unknown result type (might be due to invalid IL or missing references)
			//IL_0230: Unknown result type (might be due to invalid IL or missing references)
			//IL_0235: Unknown result type (might be due to invalid IL or missing references)
			//IL_0237: Unknown result type (might be due to invalid IL or missing references)
			//IL_023e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0243: Unknown result type (might be due to invalid IL or missing references)
			//IL_0248: Unknown result type (might be due to invalid IL or missing references)
			//IL_0255: Unknown result type (might be due to invalid IL or missing references)
			//IL_025a: Unknown result type (might be due to invalid IL or missing references)
			//IL_025c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0263: Unknown result type (might be due to invalid IL or missing references)
			//IL_0268: Unknown result type (might be due to invalid IL or missing references)
			//IL_026d: Unknown result type (might be due to invalid IL or missing references)
			//IL_027a: Unknown result type (might be due to invalid IL or missing references)
			//IL_027f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0281: Unknown result type (might be due to invalid IL or missing references)
			//IL_0288: Unknown result type (might be due to invalid IL or missing references)
			//IL_028d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0292: Unknown result type (might be due to invalid IL or missing references)
			//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
			//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
			//IL_02bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_02be: Unknown result type (might be due to invalid IL or missing references)
			//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_02cb: Unknown result type (might be due to invalid IL or missing references)
			//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
			//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
			//IL_02de: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_02f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_0306: Unknown result type (might be due to invalid IL or missing references)
			//IL_0166: Unknown result type (might be due to invalid IL or missing references)
			//IL_0171: Unknown result type (might be due to invalid IL or missing references)
			//IL_0189: Unknown result type (might be due to invalid IL or missing references)
			//IL_018b: Unknown result type (might be due to invalid IL or missing references)
			//IL_018d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0192: Unknown result type (might be due to invalid IL or missing references)
			//IL_0194: Unknown result type (might be due to invalid IL or missing references)
			//IL_0196: Unknown result type (might be due to invalid IL or missing references)
			//IL_0198: Unknown result type (might be due to invalid IL or missing references)
			//IL_019d: Unknown result type (might be due to invalid IL or missing references)
			//IL_019f: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
			//IL_0314: Unknown result type (might be due to invalid IL or missing references)
			//IL_0319: Unknown result type (might be due to invalid IL or missing references)
			//IL_031e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0320: Unknown result type (might be due to invalid IL or missing references)
			//IL_0325: Unknown result type (might be due to invalid IL or missing references)
			//IL_0329: Unknown result type (might be due to invalid IL or missing references)
			//IL_032b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0332: Unknown result type (might be due to invalid IL or missing references)
			//IL_0334: Unknown result type (might be due to invalid IL or missing references)
			//IL_033b: Unknown result type (might be due to invalid IL or missing references)
			//IL_033d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0344: Unknown result type (might be due to invalid IL or missing references)
			//IL_0349: Unknown result type (might be due to invalid IL or missing references)
			//IL_034b: Unknown result type (might be due to invalid IL or missing references)
			//IL_034d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0352: Unknown result type (might be due to invalid IL or missing references)
			//IL_0354: Unknown result type (might be due to invalid IL or missing references)
			//IL_0356: Unknown result type (might be due to invalid IL or missing references)
			//IL_0358: Unknown result type (might be due to invalid IL or missing references)
			//IL_035d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0370: Unknown result type (might be due to invalid IL or missing references)
			//IL_0372: Unknown result type (might be due to invalid IL or missing references)
			//IL_0374: Unknown result type (might be due to invalid IL or missing references)
			//IL_037e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0383: Unknown result type (might be due to invalid IL or missing references)
			//IL_0385: Unknown result type (might be due to invalid IL or missing references)
			//IL_0387: Unknown result type (might be due to invalid IL or missing references)
			//IL_0389: Unknown result type (might be due to invalid IL or missing references)
			//IL_0393: Unknown result type (might be due to invalid IL or missing references)
			//IL_0398: Unknown result type (might be due to invalid IL or missing references)
			//IL_039a: Unknown result type (might be due to invalid IL or missing references)
			//IL_039c: Unknown result type (might be due to invalid IL or missing references)
			//IL_039e: Unknown result type (might be due to invalid IL or missing references)
			//IL_03a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_03af: Unknown result type (might be due to invalid IL or missing references)
			//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_03b8: Unknown result type (might be due to invalid IL or missing references)
			//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
			//IL_03c2: Unknown result type (might be due to invalid IL or missing references)
			//IL_03c4: Unknown result type (might be due to invalid IL or missing references)
			//IL_03cb: Unknown result type (might be due to invalid IL or missing references)
			//IL_03d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_03d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_03de: Unknown result type (might be due to invalid IL or missing references)
			//IL_03e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_03e2: Unknown result type (might be due to invalid IL or missing references)
			//IL_03e4: Unknown result type (might be due to invalid IL or missing references)
			//IL_03e6: Unknown result type (might be due to invalid IL or missing references)
			int num = startIndex / batchSize;
			ShapeStream.PatchMinMaxRange(num);
			ShapeStream.BeginForEachIndex(num);
			NativeList<int3> val = new NativeList<int3>(AllocatorHandle.op_Implicit((Allocator)2));
			int num2 = SrcData.Width / SegmentsX;
			int num3 = SrcData.Height / SegmentsY;
			int num4 = SrcData.Depth / SegmentsZ;
			int3 val2 = new int3(num2, num3, num4);
			int3 val3 = new int3(1);
			int num5 = SegmentsX * SegmentsY;
			for (int i = startIndex; i < startIndex + count; i++)
			{
				int num6 = i % SegmentsX;
				int num7 = i / SegmentsX % SegmentsY;
				int num8 = i / num5;
				int3 val4 = math.max(val2 * new int3(num6, num7, num8) - val3, int3.op_Implicit(0));
				int3 val5 = math.min(val2 * new int3(num6, num7, num8) + val2 + val3, SrcData.Bounds - 1);
				val.Clear();
				int3 val6 = new int3(int.MaxValue);
				int3 val7 = new int3(int.MinValue);
				int3 val8 = int3.zero;
				for (int j = val4.z; j <= val5.z; j++)
				{
					for (int k = val4.y; k <= val5.y; k++)
					{
						for (int l = val4.x; l <= val5.x; l++)
						{
							int3 val9 = new int3(l, k, j);
							if (SrcData.Sample(val9) < iso)
							{
								val.Add(ref val9);
								val6 = math.min(val6, val9);
								val7 = math.max(val7, val9);
								val8 += val9;
							}
						}
					}
				}
				if (val.Length >= 3)
				{
					float3 val10 = float3.op_Implicit(val8 / val.Length);
					float3x3 zero = float3x3.zero;
					for (int m = 0; m < val.Length; m++)
					{
						float3 val11 = float3.op_Implicit(val[m]) - val10;
						ref float3 c = ref zero.c0;
						c += val11 * val11.x;
						ref float3 c2 = ref zero.c1;
						c2 += val11 * val11.y;
						ref float3 c3 = ref zero.c2;
						c3 += val11 * val11.z;
					}
					zero /= (float)(val.Length - 1);
					SDFMath.EigenDecomposition(zero, out var V, out var _);
					float3 val12 = math.normalize(V.c0);
					float3 val13 = math.normalize(V.c1);
					float3 val14 = math.normalize(V.c2);
					float3 val15 = new float3(float.MaxValue);
					float3 val16 = new float3(float.MinValue);
					for (int n = 0; n < val.Length; n++)
					{
						float3 val17 = float3.op_Implicit(val[n]) - val10;
						float3 val18 = new float3(math.dot(val17, val12), math.dot(val17, val13), math.dot(val17, val14));
						val15 = math.min(val15, val18);
						val16 = math.max(val16, val18);
					}
					float3 extents = (val16 - val15) * 0.5f;
					float3 val19 = (val16 + val15) * 0.5f;
					val10 = val10 + val12 * val19.x + val13 * val19.y + val14 * val19.z;
					ShapeStream.Write<Shape>(new Shape(ShapeType.OBB, val10, extents, quaternion.LookRotation(val14, val13), isAdditive: true, 0.2f));
				}
			}
			ShapeStream.EndForEachIndex();
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct ApplyCensorBoundsJob : IJobParallelFor
	{
		[NativeDisableContainerSafetyRestriction]
		public QuantizedFloatData3DArray OutputArray;

		public Reader ShapeStream;

		public unsafe void Execute(int z)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0061: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_0081: Unknown result type (might be due to invalid IL or missing references)
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0114: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_0103: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
			byte* unsafePtr = (byte*)NativeArrayUnsafeUtility.GetUnsafePtr<byte>(OutputArray.FlatArray);
			UnsafeUtility.MemSet((void*)(unsafePtr + z * OutputArray.WidthHeight), byte.MaxValue, (long)OutputArray.WidthHeight);
			for (int i = 0; i < ShapeStream.ForEachCount; i++)
			{
				ShapeStream.BeginForEachIndex(i);
				while (ShapeStream.RemainingItemCount > 0)
				{
					ref Shape reference = ref ShapeStream.Read<Shape>();
					Bounds worldFloatBounds = reference.GetBounds();
					OutputArray.ToLocalIntBounds(in worldFloatBounds, out var min, out var max);
					if (z < min.z || z >= max.z)
					{
						continue;
					}
					for (int j = min.y; j < max.y; j++)
					{
						for (int k = min.x; k < max.x; k++)
						{
							float num = reference.OBBDistance(new float3((float)k, (float)j, (float)z));
							if (!(num > 5f))
							{
								byte val = OutputArray.Compress(num);
								byte b = Math.Min(OutputArray.GetByte(k, j, z), val);
								OutputArray.SetByte(k, j, z, b);
							}
						}
					}
				}
				ShapeStream.EndForEachIndex();
			}
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct ClearBoundariesJob : IJob
	{
		public QuantizedFloatData3DArray DataArray;

		public float Iso;

		public void Execute()
		{
			//IL_0023: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
			//IL_0117: Unknown result type (might be due to invalid IL or missing references)
			//IL_0083: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
			//IL_0120: Unknown result type (might be due to invalid IL or missing references)
			//IL_0106: Unknown result type (might be due to invalid IL or missing references)
			//IL_0172: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_012a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0161: Unknown result type (might be due to invalid IL or missing references)
			//IL_0135: Unknown result type (might be due to invalid IL or missing references)
			//IL_0147: Unknown result type (might be due to invalid IL or missing references)
			float num = Iso + 1f;
			int num2 = (int)math.ceil(5f);
			for (int i = 0; i <= num2; i++)
			{
				int3 val = new int3(i);
				int3 val2 = DataArray.Bounds - 1 - i;
				if (math.any(val > val2))
				{
					break;
				}
				byte limit = (byte)math.max(num - (float)i / (10f / 255f), 0f);
				for (int j = val.y; j <= val2.y; j++)
				{
					for (int k = val.x; k <= val2.x; k++)
					{
						Limit(k, j, val.z, limit);
						Limit(k, j, val2.z, limit);
					}
				}
				for (int l = val.z; l <= val2.z; l++)
				{
					for (int m = val.x; m <= val2.x; m++)
					{
						Limit(m, val.y, l, limit);
						Limit(m, val2.y, l, limit);
					}
				}
				for (int n = val.z; n <= val2.z; n++)
				{
					for (int num3 = val.y; num3 <= val2.y; num3++)
					{
						Limit(val.x, num3, n, limit);
						Limit(val2.x, num3, n, limit);
					}
				}
			}
		}

		private void Limit(int x, int y, int z, byte limit)
		{
			DataArray.SetByte(x, y, z, Math.Max(DataArray.GetByte(x, y, z), limit));
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct CalculateDistanceFieldJob : IJobParallelFor
	{
		public float3 Origin;

		public Bounds ChunkBounds;

		public ReadOnly<Shape> Mods;

		public int Start;

		public int End;

		public int MinZ;

		[NativeDisableParallelForRestriction]
		public QuantizedFloatData3DArray DataArray;

		public bool AsStrokeStamp;

		public void Execute(int index)
		{
			int z = MinZ + index;
			for (int i = Start; i < End; i++)
			{
				Apply(Mods[i], z);
			}
		}

		private void Apply(in Shape mod, int z)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			Bounds worldFloatBounds = mod.GetBounds();
			if (!ChunkBounds.Intersects(worldFloatBounds))
			{
				return;
			}
			DataArray.ToLocalIntBounds(in worldFloatBounds, out var min, out var max);
			if (z >= min.z && z <= max.z)
			{
				min.z = z;
				max.z = z;
				switch (mod.Type)
				{
				case ShapeType.Sphere:
					ApplyDistanceOps<SphereSdf>(in mod, in min, in max);
					break;
				case ShapeType.AABB:
					ApplyDistanceOps<AABBSdf>(in mod, in min, in max);
					break;
				case ShapeType.OBB:
					ApplyDistanceOps<OBBSdf>(in mod, in min, in max);
					break;
				case ShapeType.SharpOBB:
					ApplyDistanceOps<SharpOBBSdf>(in mod, in min, in max);
					break;
				case ShapeType.Cylinder:
					ApplyDistanceOps<CylinderSdf>(in mod, in min, in max);
					break;
				case ShapeType.Capsule:
					ApplyDistanceOps<CapsuleSdf>(in mod, in min, in max);
					break;
				case ShapeType.Cone:
					ApplyDistanceOps<ConeSdf>(in mod, in min, in max);
					break;
				case ShapeType.HexPrism:
					ApplyDistanceOps<HexPrismSdf>(in mod, in min, in max);
					break;
				case (ShapeType)7:
					break;
				}
			}
		}

		private void ApplyHardOp(int x, int y, int z, float d, bool isAddtive)
		{
			byte b = DataArray.Compress(d);
			byte val = DataArray.GetByte(x, y, z);
			byte b2 = (isAddtive ? Math.Min(val, b) : Math.Max(val, (byte)(255 - b)));
			DataArray.SetByte(x, y, z, b2);
		}

		private void ApplySmoothedOp(int x, int y, int z, float d, float k, bool isAdditive)
		{
			float num = Decompress(DataArray.GetByte(x, y, z));
			float f = (isAdditive ? SmoothMin(num, d, k) : SmoothMax(d, num, k));
			byte b = DataArray.Compress(f);
			DataArray.SetByte(x, y, z, b);
		}

		internal static float Decompress(byte b)
		{
			return ((float)(int)b / 255f - 0.5f) / 0.1f;
		}

		private void ApplyDistanceOps<TSdf>(in Shape mod, in int3 min, in int3 max) where TSdf : struct, ISdf
		{
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			TSdf val = default;
			for (int i = min.z; i <= max.z; i++)
			{
				for (int j = min.y; j <= max.y; j++)
				{
					for (int k = min.x; k <= max.x; k++)
					{
						float num = val.Distance(in mod, new float3((float)k, (float)j, (float)i) + Origin);
						if (!(num > 5f))
						{
							if (AsStrokeStamp)
							{
								ApplyHardOp(k, j, i, num, isAddtive: true);
							}
							else if (mod.Smoothing > 0f)
							{
								ApplySmoothedOp(k, j, i, num, mod.Smoothing, mod.IsAdditive);
							}
							else
							{
								ApplyHardOp(k, j, i, num, mod.IsAdditive);
							}
						}
					}
				}
			}
		}

		internal static float SmoothMin(float a, float b, float k)
		{
			k *= 4f;
			float num = math.max(k - math.abs(a - b), 0f);
			return math.min(a, b) - num * num * 0.25f / k;
		}

		internal static float SmoothMax(float a, float b, float k)
		{
			return 0f - SmoothMin(a, 0f - b, k);
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct SmoothJob : IJob
	{
		public float3 Origin;

		public Bounds ChunkBounds;

		public Shape Mod;

		public QuantizedFloatData3DArray DataArray;

		private const float TaubinInflateScale = -1.03f;

		public void Execute()
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			Bounds worldFloatBounds = Mod.GetBounds();
			if (ChunkBounds.Intersects(worldFloatBounds))
			{
				DataArray.ToLocalIntBounds(in worldFloatBounds, out var min, out var max);
				ApplySmoothOp(in Mod, in min, in max);
			}
		}

		private void ApplySmoothOp(in Shape mod, in int3 min, in int3 max)
		{
			float invRadius = 1f / mod.Extents.x;
			float y = mod.Extents.y;
			SmoothPass(in mod, in min, in max, invRadius, y);
			SmoothPass(in mod, in min, in max, invRadius, y * -1.03f);
		}

		private void SmoothPass(in Shape mod, in int3 min, in int3 max, float invRadius, float strength)
		{
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_0119: Unknown result type (might be due to invalid IL or missing references)
			//IL_011b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0120: Unknown result type (might be due to invalid IL or missing references)
			//IL_012a: Unknown result type (might be due to invalid IL or missing references)
			//IL_012c: Unknown result type (might be due to invalid IL or missing references)
			//IL_012d: Unknown result type (might be due to invalid IL or missing references)
			//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
			//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
			//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f9: Unknown result type (might be due to invalid IL or missing references)
			//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
			//IL_0203: Unknown result type (might be due to invalid IL or missing references)
			//IL_020f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0214: Unknown result type (might be due to invalid IL or missing references)
			//IL_0219: Unknown result type (might be due to invalid IL or missing references)
			//IL_0225: Unknown result type (might be due to invalid IL or missing references)
			//IL_022a: Unknown result type (might be due to invalid IL or missing references)
			//IL_022f: Unknown result type (might be due to invalid IL or missing references)
			//IL_023b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0240: Unknown result type (might be due to invalid IL or missing references)
			//IL_0245: Unknown result type (might be due to invalid IL or missing references)
			float num = invRadius * invRadius;
			int width = DataArray.Width;
			int widthHeight = DataArray.WidthHeight;
			int3 val = DataArray.Bounds - 1;
			float3 val2 = Origin - mod.Position;
			for (int i = min.z; i <= max.z; i++)
			{
				for (int j = min.y; j <= max.y; j++)
				{
					float num2 = (float)i + val2.z;
					float num3 = (float)j + val2.y;
					float num4 = (num2 * num2 + num3 * num3) * num;
					if (num4 >= 1f)
					{
						continue;
					}
					int num5 = DataArray.ToIndex(min.x, j, i);
					int num6 = min.x;
					while (num6 <= max.x)
					{
						float num7 = (float)num6 + val2.x;
						float num8 = num4 + num7 * num7 * num;
						if (!(num8 >= 1f))
						{
							float num9 = strength * (1f - num8 * (3f - 2f * math.sqrt(num8)));
							int3 val3 = new int3(num6, j, i);
							float num10 = (int)DataArray.FlatArray[num5];
							float num11 = ((!(math.all(val3 > int3.zero) & math.all(val3 < val))) ? (num10 + ClampedTap(val3 + new int3(1, 0, 0)) + ClampedTap(val3 - new int3(1, 0, 0)) + ClampedTap(val3 + new int3(0, 1, 0)) + ClampedTap(val3 - new int3(0, 1, 0)) + ClampedTap(val3 + new int3(0, 0, 1)) + ClampedTap(val3 - new int3(0, 0, 1))) : (num10 + (float)(int)DataArray.FlatArray[num5 - 1] + (float)(int)DataArray.FlatArray[num5 + 1] + (float)(int)DataArray.FlatArray[num5 - width] + (float)(int)DataArray.FlatArray[num5 + width] + (float)(int)DataArray.FlatArray[num5 - widthHeight] + (float)(int)DataArray.FlatArray[num5 + widthHeight]));
							float num12 = math.clamp(math.lerp(num10, num11 * (1f / 7f), num9), 0f, 255f);
							DataArray.FlatArray[num5] = (byte)math.round(num12);
						}
						num6++;
						num5++;
					}
				}
			}
		}

		private float ClampedTap(int3 c)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			c = math.clamp(c, int3.zero, DataArray.Bounds - 1);
			return (int)DataArray.GetByte(c.x, c.y, c.z);
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct CompositeStrokeJob : IJob
	{
		[ReadOnly]
		public NativeArray<byte> Base;

		[ReadOnly]
		public NativeArray<byte> Stroke;

		public QuantizedFloatData3DArray DataArray;

		public bool IsAdditive;

		public float Smoothing;

		public void Execute()
		{
			for (int i = 0; i < Base.Length; i++)
			{
				byte b = Base[i];
				byte b2 = Stroke[i];
				if (b2 == byte.MaxValue)
				{
					DataArray.FlatArray[i] = b;
				}
				else if (Smoothing > 0f)
				{
					float num = CalculateDistanceFieldJob.Decompress(b);
					float num2 = CalculateDistanceFieldJob.Decompress(b2);
					float f = (IsAdditive ? CalculateDistanceFieldJob.SmoothMin(num, num2, Smoothing) : CalculateDistanceFieldJob.SmoothMax(num2, num, Smoothing));
					DataArray.FlatArray[i] = DataArray.Compress(f);
				}
				else
				{
					DataArray.FlatArray[i] = (IsAdditive ? Math.Min(b, b2) : Math.Max(b, (byte)(255 - b2)));
				}
			}
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct GrabJob : IJobParallelFor
	{
		public float3 Origin;

		public FixedList128Bytes<GrabHandle> Handles;

		public float Radius;

		public int3 Min;

		public int3 Max;

		[ReadOnly]
		public QuantizedFloatData3DArray Base;

		[ReadOnly]
		public QuantizedFloatData3DArray Payload;

		[NativeDisableParallelForRestriction]
		public QuantizedFloatData3DArray Moved;

		[NativeDisableParallelForRestriction]
		public QuantizedFloatData3DArray MovedPayload;

		private const int InverseIterations = 8;

		public void Execute(int z)
		{
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0139: Unknown result type (might be due to invalid IL or missing references)
			//IL_013c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0141: Unknown result type (might be due to invalid IL or missing references)
			//IL_0146: Unknown result type (might be due to invalid IL or missing references)
			//IL_014e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0162: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0102: Unknown result type (might be due to invalid IL or missing references)
			//IL_0107: Unknown result type (might be due to invalid IL or missing references)
			//IL_010c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0123: Unknown result type (might be due to invalid IL or missing references)
			//IL_0125: Unknown result type (might be due to invalid IL or missing references)
			//IL_0127: Unknown result type (might be due to invalid IL or missing references)
			//IL_012c: Unknown result type (might be due to invalid IL or missing references)
			int widthHeight = Base.WidthHeight;
			NativeArray<byte>.Copy(Base.FlatArray, z * widthHeight, Moved.FlatArray, z * widthHeight, widthHeight);
			NativeArray<byte>.Copy(Payload.FlatArray, z * widthHeight, MovedPayload.FlatArray, z * widthHeight, widthHeight);
			if (z < Min.z || z > Max.z)
			{
				return;
			}
			float num = 1f / Radius;
			for (int i = Min.y; i <= Max.y; i++)
			{
				for (int j = Min.x; j <= Max.x; j++)
				{
					float3 val = new float3((float)j, (float)i, (float)z) + Origin;
					float3 val2 = val;
					for (int k = 0; k < 8; k++)
					{
						float3 val3 = float3.zero;
						for (int l = 0; l < Handles.Length; l++)
						{
							val3 += Handles[l].Offset * Falloff(math.length(val2 - Handles[l].Centre) * num);
						}
						val2 = val - val3;
					}
					float3 p = val2 - Origin;
					if (!(Payload.SampleTrilinear(p) <= 0f))
					{
						float num2 = Base.SampleTrilinear(p);
						byte b = Base.GetByte(j, i, z);
						bool flag = Payload.GetByte(j, i, z) > 0 || num2 < (float)(int)b;
						Moved.SetByte(j, i, z, flag ? ((byte)math.round(num2)) : b);
						MovedPayload.SetByte(j, i, z, (byte)(flag ? byte.MaxValue : 0));
					}
				}
			}
		}
	}

	[BurstCompile(/*Could not decode attribute arguments.*/)]
	internal struct InitGrabPayloadJob : IJob
	{
		public float3 Origin;

		public FixedList128Bytes<GrabHandle> Handles;

		public float Radius;

		public QuantizedFloatData3DArray Payload;

		public void Execute()
		{
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Unknown result type (might be due to invalid IL or missing references)
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_0075: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			//IL_0107: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Unknown result type (might be due to invalid IL or missing references)
			NativeArrayEx.MemClear(in Payload.FlatArray);
			float num = Radius * Radius;
			for (int i = 0; i < Handles.Length; i++)
			{
				float3 val = Handles[i].Centre - Origin;
				int3 val2 = math.max((int3)math.floor(val - Radius), int3.op_Implicit(0));
				int3 val3 = math.min((int3)math.ceil(val + Radius), Payload.Bounds - 1);
				for (int j = val2.z; j <= val3.z; j++)
				{
					for (int k = val2.y; k <= val3.y; k++)
					{
						for (int l = val2.x; l <= val3.x; l++)
						{
							if (math.distancesq(new float3((float)l, (float)k, (float)j), val) < num)
							{
								Payload.SetByte(l, k, j, byte.MaxValue);
							}
						}
					}
				}
			}
		}
	}

	private const float BytesToVoxels = 10f / 255f;

	internal static void Redistance(QuantizedFloatData3DArray data, float iso, int3 changedMin, int3 changedMax)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		RedistanceBoxes(changedMin, changedMax, data.Bounds - 1, out var writeMin, out var writeMax, out var readMin, out var readMax);
		Redistance(data, data, iso, writeMin, writeMax, readMin, readMax);
	}

	internal static void RedistanceBoxes(int3 changedMin, int3 changedMax, int3 gridMax, out int3 writeMin, out int3 writeMax, out int3 readMin, out int3 readMax)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		int num = (int)math.ceil(5f);
		writeMin = math.max(changedMin - num, int3.op_Implicit(0));
		writeMax = math.min(changedMax + num, gridMax);
		readMin = math.max(writeMin - num - 1, int3.op_Implicit(0));
		readMax = math.min(writeMax + num + 1, gridMax);
	}

	private static void Redistance(QuantizedFloatData3DArray source, QuantizedFloatData3DArray target, float iso, int3 writeMin, int3 writeMax, int3 min, int3 max)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_030a: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0429: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0401: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		//IL_034e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		int3 val = max - min + 3;
		int num = val.x * val.y;
		NativeArray<float> dist = new NativeArray<float>(num * val.z, (Allocator)2, (NativeArrayOptions)0);
		NativeArray<bool> val2 = new NativeArray<bool>(dist.Length, (Allocator)2, (NativeArrayOptions)1);
		for (int i = 0; i < dist.Length; i++)
		{
			dist[i] = float.MaxValue;
		}
		for (int j = min.z; j <= max.z; j++)
		{
			for (int k = min.y; k <= max.y; k++)
			{
				for (int l = min.x; l <= max.x; l++)
				{
					int3 val3 = new int3(l, k, j);
					float num2 = (int)source.GetByte(l, k, j);
					float3 val4 = new float3(1000000f);
					for (int m = 0; m < 3; m++)
					{
						int3 val5 = val3;
						int num3 = m;
						int num4 = val5[num3];
						val5[num3] = num4 + 1;
						if (val5[m] <= max[m])
						{
							float num5 = (int)source.GetByte(val5.x, val5.y, val5.z);
							if (num2 < iso != num5 < iso)
							{
								val4[m] = math.min(val4[m], (iso - num2) / (num5 - num2));
							}
						}
						int3 val6 = val3;
						num4 = m;
						num3 = val6[num4];
						val6[num4] = num3 - 1;
						if (val6[m] >= min[m])
						{
							float num6 = (int)source.GetByte(val6.x, val6.y, val6.z);
							if (num6 < iso != num2 < iso)
							{
								val4[m] = math.min(val4[m], 1f - (iso - num6) / (num2 - num6));
							}
						}
					}
					float3 val7 = math.max(val4, float3.op_Implicit(0.001f));
					if (!(math.cmin(val7) > 1f))
					{
						int num7 = PaddedIndex(val3 - min, val);
						val2[num7] = true;
						dist[num7] = math.rsqrt(math.csum(1f / (val7 * val7)));
					}
				}
			}
		}
		FixedList64Bytes<int> offsets = default;
		FixedList64Bytes<float> weights = default;
		for (int n = -1; n <= 0; n++)
		{
			for (int num8 = -1; num8 <= 1; num8++)
			{
				for (int num9 = -1; num9 <= 1; num9++)
				{
					if (n != 0 || (num8 <= 0 && (num8 != 0 || num9 < 0)))
					{
						int num3 = num9 + num8 * val.x + n * num;
						offsets.Add(ref num3);
						float num10 = math.sqrt((float)(num9 * num9 + num8 * num8 + n * n));
						weights.Add(ref num10);
					}
				}
			}
		}
		ChamferPass(dist, val, in offsets, in weights, forward: true);
		ChamferPass(dist, val, in offsets, in weights, forward: false);
		int num11 = (int)iso;
		for (int num12 = writeMin.z; num12 <= writeMax.z; num12++)
		{
			for (int num13 = writeMin.y; num13 <= writeMax.y; num13++)
			{
				for (int num14 = writeMin.x; num14 <= writeMax.x; num14++)
				{
					int num15 = PaddedIndex(new int3(num14, num13, num12) - min, val);
					byte b = source.GetByte(num14, num13, num12);
					bool flag = (float)(int)b < iso;
					float num16 = math.min(dist[num15], 5f);
					if (val2[num15] && math.abs((float)(int)b - iso) * (10f / 255f) <= num16 + 0.5f)
					{
						target.SetByte(num14, num13, num12, b);
						continue;
					}
					int num17 = target.Compress(flag ? (0f - num16) : num16);
					target.SetByte(num14, num13, num12, (byte)(flag ? math.min(num17, num11 - 1) : math.max(num17, num11)));
				}
			}
		}
		dist.Dispose();
		val2.Dispose();
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static int PaddedIndex(int3 local, int3 paddedSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		return local.x + 1 + (local.y + 1) * paddedSize.x + (local.z + 1) * paddedSize.x * paddedSize.y;
	}

	private static void ChamferPass(NativeArray<float> dist, int3 size, in FixedList64Bytes<int> offsets, in FixedList64Bytes<float> weights, bool forward)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		int num = size.x * size.y;
		int num2 = (forward ? 1 : (-1));
		int3 val = (int3)(forward ? new int3(1) : (size - 2));
		int3 val2 = (forward ? (size - 1) : int3.zero);
		for (int i = val.z; i != val2.z; i += num2)
		{
			for (int j = val.y; j != val2.y; j += num2)
			{
				int num3 = val.x + j * size.x + i * num;
				int num4 = val.x;
				while (num4 != val2.x)
				{
					float num5 = dist[num3];
					for (int k = 0; k < offsets.Length; k++)
					{
						num5 = math.min(num5, dist[num3 + num2 * offsets[k]] + weights[k]);
					}
					dist[num3] = num5;
					num4 += num2;
					num3 += num2;
				}
			}
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static float Falloff(float t)
	{
		t = math.saturate(t);
		return 1f - t * t * (3f - 2f * t);
	}
}
