using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Development.Attributes;
using Rust;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

[BurstCompile]
[ResetStaticFields]
public class TattooTextureLoad
{
	private struct Dxt5Block
	{
		public ulong alpha;

		public ulong color;
	}

	[BurstCompile]
	private struct DownsampleJob : IJobParallelFor
	{
		[NativeDisableParallelForRestriction]
		public NativeArray<Color32> pixels;

		public int4 source;

		public int4 target;

		public void Execute(int index)
		{
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_0069: Unknown result type (might be due to invalid IL or missing references)
			//IL_0071: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_007d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0094: Unknown result type (might be due to invalid IL or missing references)
			//IL_0099: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
			int num = index % target.x * 2;
			int num2 = index / target.x * 2;
			int x = math.min(num + 1, source.x - 1);
			int y = math.min(num2 + 1, source.y - 1);
			float4 val = Weighted(num, num2) + Weighted(x, num2) + Weighted(num, y) + Weighted(x, y);
			float3 val2 = ((val.w > 0f) ? (val.xyz / val.w) : float3.zero);
			pixels[target.z + index] = new Color32((byte)math.round(val2.x), (byte)math.round(val2.y), (byte)math.round(val2.z), (byte)math.round(val.w / 4f));
		}

		private float4 Weighted(int x, int y)
		{
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			Color32 val = pixels[source.z + y * source.x + x];
			return new float4(new float3((float)(int)val.r, (float)(int)val.g, (float)(int)val.b) * (float)(int)val.a, (float)(int)val.a);
		}
	}

	[BurstCompile]
	private struct CompressJob : IJobParallelFor
	{
		[ReadOnly]
		public NativeArray<Color32> pixels;

		[ReadOnly]
		public NativeArray<int4> levels;

		[WriteOnly]
		public NativeArray<Dxt5Block> blocks;

		public void Execute(int index)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0085: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_0094: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			int4 val = levels[0];
			for (int num = levels.Length - 1; num > 0; num--)
			{
				if (index >= levels[num].w)
				{
					val = levels[num];
					break;
				}
			}
			int num2 = index - val.w;
			int num3 = (val.x + 3) / 4;
			int2 origin = new int2(num2 % num3 * 4, num2 / num3 * 4);
			blocks[index] = new Dxt5Block
			{
				alpha = EncodeAlpha(val, origin),
				color = EncodeColor(val, origin)
			};
		}

		private int4 Texel(int4 level, int2 origin, int texel)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			int num = math.min(origin.x + (texel & 3), level.x - 1);
			int num2 = math.min(origin.y + (texel >> 2), level.y - 1);
			Color32 val = pixels[level.z + num2 * level.x + num];
			return new int4((int)val.r, (int)val.g, (int)val.b, (int)val.a);
		}

		private ulong EncodeAlpha(int4 level, int2 origin)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_004b: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			uint num = 255u;
			uint num2 = 0u;
			for (int i = 0; i < 16; i++)
			{
				uint w = (uint)Texel(level, origin, i).w;
				num = math.min(num, w);
				num2 = math.max(num2, w);
			}
			ulong num3 = num2 | ((ulong)num << 8);
			if (num2 == num)
			{
				return num3;
			}
			for (int j = 0; j < 16; j++)
			{
				int num4 = (int)math.round((float)(Texel(level, origin, j).w - num) * 7f / (float)(num2 - num));
				num3 |= (ulong)((long)(num4 switch
				{
					0 => 1, 
					7 => 0, 
					_ => 8 - num4, 
				}) << 16 + j * 3);
			}
			return num3;
		}

		private ulong EncodeColor(int4 level, int2 origin)
		{
			//IL_0003: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_0058: Unknown result type (might be due to invalid IL or missing references)
			//IL_0082: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			//IL_0061: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_009d: Unknown result type (might be due to invalid IL or missing references)
			//IL_009e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
			//IL_0123: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00da: Unknown result type (might be due to invalid IL or missing references)
			//IL_00db: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_0104: Unknown result type (might be due to invalid IL or missing references)
			//IL_012f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0130: Unknown result type (might be due to invalid IL or missing references)
			//IL_0137: Unknown result type (might be due to invalid IL or missing references)
			//IL_0138: Unknown result type (might be due to invalid IL or missing references)
			//IL_013f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0141: Unknown result type (might be due to invalid IL or missing references)
			//IL_0148: Unknown result type (might be due to invalid IL or missing references)
			//IL_014d: Unknown result type (might be due to invalid IL or missing references)
			//IL_014f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0151: Unknown result type (might be due to invalid IL or missing references)
			//IL_0165: Unknown result type (might be due to invalid IL or missing references)
			//IL_016a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0177: Unknown result type (might be due to invalid IL or missing references)
			//IL_019b: Unknown result type (might be due to invalid IL or missing references)
			//IL_019c: Unknown result type (might be due to invalid IL or missing references)
			//IL_019e: Unknown result type (might be due to invalid IL or missing references)
			//IL_019f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0196: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
			//IL_01be: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
			//IL_021b: Unknown result type (might be due to invalid IL or missing references)
			//IL_021c: Unknown result type (might be due to invalid IL or missing references)
			//IL_021d: Unknown result type (might be due to invalid IL or missing references)
			//IL_021f: Unknown result type (might be due to invalid IL or missing references)
			//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ef: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
			//IL_0230: Unknown result type (might be due to invalid IL or missing references)
			//IL_0231: Unknown result type (might be due to invalid IL or missing references)
			//IL_0202: Unknown result type (might be due to invalid IL or missing references)
			//IL_0207: Unknown result type (might be due to invalid IL or missing references)
			//IL_020c: Unknown result type (might be due to invalid IL or missing references)
			float3 val = new float3(0);
			int num = 0;
			for (int i = 0; i < 16; i++)
			{
				int4 val2 = Texel(level, origin, i);
				if (val2.w != 0)
				{
					val += float3.op_Implicit(val2.xyz);
					num++;
				}
			}
			if (num == 0)
			{
				return 0uL;
			}
			val /= (float)num;
			if (IsSingleColor(level, origin))
			{
				int4 val3 = Texel(level, origin, FirstVisibleTexel(level, origin));
				return EncodeSingleColor(val3.xyz);
			}
			float3 val4 = new float3(0);
			float3 val5 = new float3(0);
			float3 val6 = new float3(0);
			for (int j = 0; j < 16; j++)
			{
				int4 val7 = Texel(level, origin, j);
				if (val7.w != 0)
				{
					float3 val8 = float3.op_Implicit(val7.xyz) - val;
					val4 += val8 * val8.x;
					val5 += val8 * val8.y;
					val6 += val8 * val8.z;
				}
			}
			float3 val9 = new float3(1f, 1f, 1f);
			for (int k = 0; k < 4; k++)
			{
				val9 = new float3(math.dot(val4, val9), math.dot(val5, val9), math.dot(val6, val9));
				val9 /= math.max(math.cmax(math.abs(val9)), 1E-06f);
			}
			if (math.lengthsq(val9) < 1E-06f)
			{
				val9 = new float3(0.299f, 0.587f, 0.114f);
			}
			float3 start = val;
			float3 end = val;
			float num2 = float.MinValue;
			float num3 = float.MaxValue;
			for (int l = 0; l < 16; l++)
			{
				int4 val10 = Texel(level, origin, l);
				if (val10.w != 0)
				{
					float num4 = math.dot(float3.op_Implicit(val10.xyz), val9);
					if (num4 > num2)
					{
						num2 = num4;
						start = float3.op_Implicit(val10.xyz);
					}
					if (num4 < num3)
					{
						num3 = num4;
						end = float3.op_Implicit(val10.xyz);
					}
				}
			}
			ulong num5 = EncodeEndpoints(level, origin, start, end, out var error);
			for (int m = 0; m < 2; m++)
			{
				ulong num6 = Refine(level, origin, num5, out var error2);
				if (error2 >= error)
				{
					break;
				}
				num5 = num6;
				error = error2;
			}
			return num5;
		}

		private ulong Refine(int4 level, int2 origin, ulong block, out int error)
		{
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_003e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0105: Unknown result type (might be due to invalid IL or missing references)
			//IL_0107: Unknown result type (might be due to invalid IL or missing references)
			//IL_010c: Unknown result type (might be due to invalid IL or missing references)
			//IL_010f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0114: Unknown result type (might be due to invalid IL or missing references)
			//IL_011b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0120: Unknown result type (might be due to invalid IL or missing references)
			//IL_0122: Unknown result type (might be due to invalid IL or missing references)
			//IL_0125: Unknown result type (might be due to invalid IL or missing references)
			//IL_012a: Unknown result type (might be due to invalid IL or missing references)
			//IL_012c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0131: Unknown result type (might be due to invalid IL or missing references)
			//IL_0138: Unknown result type (might be due to invalid IL or missing references)
			//IL_013d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0140: Unknown result type (might be due to invalid IL or missing references)
			//IL_0141: Unknown result type (might be due to invalid IL or missing references)
			//IL_0142: Unknown result type (might be due to invalid IL or missing references)
			//IL_0144: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00db: Unknown result type (might be due to invalid IL or missing references)
			error = int.MaxValue;
			float num = 0f;
			float num2 = 0f;
			float num3 = 0f;
			float3 val = new float3(0);
			float3 val2 = new float3(0);
			for (int i = 0; i < 16; i++)
			{
				int4 val3 = Texel(level, origin, i);
				if (val3.w != 0)
				{
					float num4 = ((int)(block >> 32 + i * 2) & 3) switch
					{
						2 => 2f / 3f, 
						1 => 0f, 
						0 => 1f, 
						_ => 1f / 3f, 
					};
					float num5 = 1f - num4;
					num += num4 * num4;
					num2 += num5 * num5;
					num3 += num4 * num5;
					val += num4 * float3.op_Implicit(val3.xyz);
					val2 += num5 * float3.op_Implicit(val3.xyz);
				}
			}
			float num6 = num * num2 - num3 * num3;
			if (math.abs(num6) < 1E-06f)
			{
				return block;
			}
			float3 start = (val * num2 - val2 * num3) / num6;
			float3 end = (val2 * num - val * num3) / num6;
			return EncodeEndpoints(level, origin, start, end, out error);
		}

		private ulong EncodeEndpoints(int4 level, int2 origin, float3 start, float3 end, out int error)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0023: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_003e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0046: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			//IL_0068: Unknown result type (might be due to invalid IL or missing references)
			//IL_006d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_0078: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_0085: Unknown result type (might be due to invalid IL or missing references)
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			//IL_009b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
			ulong num = To565(start);
			ulong num2 = To565(end);
			if (num < num2)
			{
				ulong num3 = num2;
				ulong num4 = num;
				num = num3;
				num2 = num4;
			}
			int3 val = From565(num);
			int3 val2 = From565(num2);
			int3 b = (2 * val + val2) / 3;
			int3 b2 = (val + 2 * val2) / 3;
			ulong num5 = 0uL;
			error = 0;
			for (int i = 0; i < 16; i++)
			{
				int4 val3 = Texel(level, origin, i);
				int4 val4 = new int4(DistanceSquared(val3.xyz, val), DistanceSquared(val3.xyz, val2), DistanceSquared(val3.xyz, b), DistanceSquared(val3.xyz, b2));
				int num6 = 0;
				for (int j = 1; j < 4; j++)
				{
					if (val4[j] < val4[num6])
					{
						num6 = j;
					}
				}
				num5 |= (ulong)((long)num6 << i * 2);
				if (val3.w > 0)
				{
					error += val4[num6];
				}
			}
			return num | (num2 << 16) | (num5 << 32);
		}

		private int FirstVisibleTexel(int4 level, int2 origin)
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			for (int i = 0; i < 16; i++)
			{
				if (Texel(level, origin, i).w > 0)
				{
					return i;
				}
			}
			return 0;
		}

		private bool IsSingleColor(int4 level, int2 origin)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0004: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_0032: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			int4 val = Texel(level, origin, FirstVisibleTexel(level, origin));
			int3 xyz = val.xyz;
			for (int i = 0; i < 16; i++)
			{
				int4 val2 = Texel(level, origin, i);
				if (val2.w > 0 && math.any(val2.xyz != xyz))
				{
					return false;
				}
			}
			return true;
		}

		private static ulong EncodeSingleColor(int3 color)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			int2 val = NearestThird(color.x, 5);
			int2 val2 = NearestThird(color.y, 6);
			int2 val3 = NearestThird(color.z, 5);
			ulong num = (ulong)((val.x << 11) | (val2.x << 5) | val3.x);
			ulong num2 = (ulong)((val.y << 11) | (val2.y << 5) | val3.y);
			if (num == num2)
			{
				return num | (num2 << 16);
			}
			if (num > num2)
			{
				return num | (num2 << 16) | 0xAAAAAAAA00000000uL;
			}
			return num2 | (num << 16) | 0xFFFFFFFF00000000uL;
		}

		private static int2 NearestThird(int value, int bits)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_009a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0079: Unknown result type (might be due to invalid IL or missing references)
			int num = (1 << bits) - 1;
			int2 result = new int2(0, 0);
			int num2 = int.MaxValue;
			for (int i = 0; i <= num; i++)
			{
				int num3 = math.clamp((int)math.round((float)((3 * value - 2 * Expand(i, bits)) * num) / 255f), 0, num);
				for (int j = math.max(0, num3 - 1); j <= math.min(num, num3 + 1); j++)
				{
					int num4 = math.abs((2 * Expand(i, bits) + Expand(j, bits)) / 3 - value);
					if (num4 < num2)
					{
						num2 = num4;
						result = new int2(i, j);
					}
				}
			}
			return result;
		}

		private static int Expand(int value, int bits)
		{
			if (bits != 5)
			{
				return (value << 2) | (value >> 4);
			}
			return (value << 3) | (value >> 2);
		}

		private static int DistanceSquared(int3 a, int3 b)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_0009: Unknown result type (might be due to invalid IL or missing references)
			return math.dot(a - b, a - b);
		}

		private static ulong To565(float3 color)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			float3 val = math.clamp(math.round(color), float3.op_Implicit(0f), float3.op_Implicit(255f));
			return To565(new int3((int)val.x, (int)val.y, (int)val.z));
		}

		private static ulong To565(int3 color)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			int num = (color.x * 31 + 127) / 255;
			int num2 = (color.y * 63 + 127) / 255;
			int num3 = (color.z * 31 + 127) / 255;
			return (ulong)((num << 11) | (num2 << 5) | num3);
		}

		private static int3 From565(ulong color)
		{
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			int num = (int)(color >> 11) & 0x1F;
			int num2 = (int)(color >> 5) & 0x3F;
			int num3 = (int)color & 0x1F;
			return new int3((num << 3) | (num >> 2), (num2 << 2) | (num2 >> 4), (num3 << 3) | (num3 >> 2));
		}
	}

	private static readonly List<TattooTextureLoad> releasing = new List<TattooTextureLoad>();

	private static Coroutine releasePump;

	private NativeArray<Color32> pixels;

	private NativeArray<Dxt5Block> blocks;

	private NativeArray<int4> levels;

	private readonly int maxWidth;

	private readonly int maxHeight;

	private readonly Task decode;

	private int width;

	private int height;

	private int blockCount;

	private JobHandle compress;

	private bool compressing;

	private bool released;

	public Exception Error => decode.Exception?.GetBaseException();

	public unsafe TattooTextureLoad(string path, int maxWidth, int maxHeight)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		TattooTextureLoad tattooTextureLoad = this;
		this.maxWidth = maxWidth;
		this.maxHeight = maxHeight;
		CountMips(maxWidth, maxHeight, default, out var pixelCount, out var num);
		pixels = new NativeArray<Color32>(pixelCount, (Allocator)4, (NativeArrayOptions)0);
		blocks = new NativeArray<Dxt5Block>(num, (Allocator)4, (NativeArrayOptions)0);
		IntPtr output = (IntPtr)NativeArrayUnsafeUtility.GetUnsafePtr<Color32>(pixels);
		decode = Task.Run(() =>
		{
			tattooTextureLoad.Decode(path, (Color32*)(void*)output);
		});
	}

	public bool IsDone()
	{
		if (!decode.IsCompleted)
		{
			return false;
		}
		if (decode.IsFaulted)
		{
			return true;
		}
		if (!compressing)
		{
			ScheduleCompress();
			compressing = true;
			return false;
		}
		return compress.IsCompleted;
	}

	public Texture2D TakeTexture(int skipMips = 0)
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Expected Obj, but got Unknown
		if (decode.IsFaulted || !compressing)
		{
			return null;
		}
		using (TimeWarning.New("Tattoo.Upload"))
		{
			compress.Complete();
			int4 val = levels[math.min(skipMips, levels.Length - 1)];
			Texture2D val2 = new Texture2D(val.x, val.y, (TextureFormat)12, MipCount(val.x, val.y), false);
			val2.LoadRawTextureData<Dxt5Block>(blocks.GetSubArray(val.w, blockCount - val.w));
			val2.Apply(false, true);
			return val2;
		}
	}

	public void Release()
	{
		if (released)
		{
			return;
		}
		released = true;
		if (!TryDispose())
		{
			releasing.Add(this);
			if (releasePump == null)
			{
				releasePump = ((MonoBehaviour)Global.Runner).StartCoroutine(DisposeReleased());
			}
		}
	}

	private static IEnumerator DisposeReleased()
	{
		while (releasing.Count > 0)
		{
			releasing.RemoveAll((TattooTextureLoad load) => load.TryDispose());
			yield return null;
		}
		releasePump = null;
	}

	private bool TryDispose()
	{
		if (!decode.IsCompleted || (compressing && !compress.IsCompleted))
		{
			return false;
		}
		compress.Complete();
		pixels.Dispose();
		blocks.Dispose();
		if (levels.IsCreated)
		{
			levels.Dispose();
		}
		return true;
	}

	private unsafe void Decode(string path, Color32* output)
	{
		byte[] png = File.ReadAllBytes(path);
		if (!TattooPngDecoder.TryReadHeader(png, out var num, out var num2, out var _) || num > maxWidth || num2 > maxHeight || num % 4 != 0 || num2 % 4 != 0)
		{
			throw new InvalidDataException("Unsupported PNG");
		}
		TattooPngDecoder.Decode(png, num, num2, output);
		width = num;
		height = num2;
	}

	private void ScheduleCompress()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		levels = new NativeArray<int4>(MipCount(width, height), (Allocator)4, (NativeArrayOptions)1);
		CountMips(width, height, levels, out var _, out blockCount);
		JobHandle val = default;
		for (int i = 1; i < levels.Length; i++)
		{
			int4 val2 = levels[i];
			val = IJobParallelForExtensions.Schedule<DownsampleJob>(new DownsampleJob
			{
				pixels = pixels,
				source = levels[i - 1],
				target = val2
			}, val2.x * val2.y, 1024, val);
		}
		compress = IJobParallelForExtensions.Schedule<CompressJob>(new CompressJob
		{
			pixels = pixels,
			levels = levels,
			blocks = blocks
		}, blockCount, 64, val);
		JobHandle.ScheduleBatchedJobs();
	}

	private static int MipCount(int width, int height)
	{
		return 1 + (int)math.floor(math.log2((float)math.max(width, height)));
	}

	private static void CountMips(int width, int height, NativeArray<int4> levels, out int pixelCount, out int blockCount)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		pixelCount = 0;
		blockCount = 0;
		for (int i = 0; i < MipCount(width, height); i++)
		{
			int num = math.max(1, width >> i);
			int num2 = math.max(1, height >> i);
			if (levels.IsCreated)
			{
				levels[i] = new int4(num, num2, pixelCount, blockCount);
			}
			pixelCount += num * num2;
			blockCount += (num + 3) / 4 * ((num2 + 3) / 4);
		}
	}
}
