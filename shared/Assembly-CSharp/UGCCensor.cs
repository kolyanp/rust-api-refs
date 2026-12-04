using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

[BurstCompile]
public static class UGCCensor
{
	[BurstCompile]
	private struct AverageBlocksJob : IJob
	{
		private const int SampleStep = 4;

		[ReadOnly]
		public NativeArray<Color32> pixels;

		public int2 size;

		public int2 blockCount;

		public NativeArray<float4> blocks;

		public void Execute()
		{
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
			//IL_0156: Unknown result type (might be due to invalid IL or missing references)
			//IL_016b: Unknown result type (might be due to invalid IL or missing references)
			//IL_017e: Unknown result type (might be due to invalid IL or missing references)
			//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
			NativeArray<int> val = new NativeArray<int>(blocks.Length, (Allocator)2, (NativeArrayOptions)1);
			for (int i = 0; i < size.y; i += 4)
			{
				int num = i * blockCount.y / size.y * blockCount.x;
				for (int j = 0; j < size.x; j += 4)
				{
					Color32 val2 = pixels[i * size.x + j];
					float num2 = (float)(int)val2.a / 255f;
					int num3 = num + j * blockCount.x / size.x;
					ref NativeArray<float4> reference = ref blocks;
					int num4 = num3;
					reference[num4] += new float4((float)(int)val2.r * num2, (float)(int)val2.g * num2, (float)(int)val2.b * num2, (float)(int)val2.a) / 255f;
					num4 = num3;
					int num5 = val[num4];
					val[num4] = num5 + 1;
				}
			}
			float num6 = 0f;
			for (int k = 0; k < blocks.Length; k++)
			{
				ref NativeArray<float4> reference = ref blocks;
				int num5 = k;
				reference[num5] /= (float)math.max(1, val[k]);
				num6 = math.max(num6, blocks[k].w);
			}
			for (int l = 0; l < blocks.Length; l++)
			{
				if (!(num6 > 0f))
				{
					break;
				}
				ref NativeArray<float4> reference = ref blocks;
				int num5 = l;
				reference[num5] /= num6;
			}
		}
	}

	[BurstCompile]
	private struct StretchBlocksJob : IJobParallelFor
	{
		[ReadOnly]
		public NativeArray<float4> blocks;

		public int2 blockCount;

		[WriteOnly]
		public NativeArray<Color32> pixels;

		public int2 size;

		public void Execute(int index)
		{
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Unknown result type (might be due to invalid IL or missing references)
			//IL_0069: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_0078: Unknown result type (might be due to invalid IL or missing references)
			//IL_0079: Unknown result type (might be due to invalid IL or missing references)
			//IL_007e: Unknown result type (might be due to invalid IL or missing references)
			//IL_007f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0081: Unknown result type (might be due to invalid IL or missing references)
			//IL_0087: Unknown result type (might be due to invalid IL or missing references)
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			//IL_0097: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_0099: Unknown result type (might be due to invalid IL or missing references)
			//IL_009e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
			//IL_010f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0116: Unknown result type (might be due to invalid IL or missing references)
			//IL_0121: Unknown result type (might be due to invalid IL or missing references)
			//IL_0133: Unknown result type (might be due to invalid IL or missing references)
			//IL_013a: Unknown result type (might be due to invalid IL or missing references)
			//IL_013f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0145: Unknown result type (might be due to invalid IL or missing references)
			//IL_014a: Unknown result type (might be due to invalid IL or missing references)
			//IL_014b: Unknown result type (might be due to invalid IL or missing references)
			//IL_014c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0152: Unknown result type (might be due to invalid IL or missing references)
			//IL_0157: Unknown result type (might be due to invalid IL or missing references)
			//IL_0159: Unknown result type (might be due to invalid IL or missing references)
			//IL_0170: Unknown result type (might be due to invalid IL or missing references)
			//IL_0175: Unknown result type (might be due to invalid IL or missing references)
			//IL_017c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0167: Unknown result type (might be due to invalid IL or missing references)
			//IL_0181: Unknown result type (might be due to invalid IL or missing references)
			//IL_018a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0198: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
			float2 val = math.clamp((float2.op_Implicit(new int2(index % size.x, index / size.x)) + 0.5f) * float2.op_Implicit(blockCount) / float2.op_Implicit(size) - 0.5f, float2.op_Implicit(0f), float2.op_Implicit(blockCount - 1));
			int2 val2 = (int2)val;
			int2 val3 = math.min(val2 + 1, blockCount - 1);
			float2 val4 = val - float2.op_Implicit(val2);
			float4 val5 = math.lerp(blocks[val2.y * blockCount.x + val2.x], blocks[val2.y * blockCount.x + val3.x], val4.x);
			float4 val6 = math.lerp(blocks[val3.y * blockCount.x + val2.x], blocks[val3.y * blockCount.x + val3.x], val4.x);
			float4 val7 = math.lerp(val5, val6, val4.y);
			float3 val8 = ((val7.w > 0f) ? (val7.xyz / val7.w) : float3.zero);
			pixels[index] = new Color32((byte)(val8.x * 255f), (byte)(val8.y * 255f), (byte)(val8.z * 255f), (byte)(val7.w * 255f));
		}
	}

	public const BaseEntity.Flags BadContentFlag = BaseEntity.Flags.Reserved15;

	private const int BlurBlocks = 4;

	public static void Blur(Texture2D texture)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		int2 val = new int2(((Texture)texture).width, ((Texture)texture).height);
		int2 val2 = ((val.x >= val.y) ? new int2(4, math.max(1, 4 * val.y / val.x)) : new int2(math.max(1, 4 * val.x / val.y), 4));
		Color32[] pixels = texture.GetPixels32();
		NativeArray<Color32> pixels2 = new NativeArray<Color32>(pixels, (Allocator)3);
		NativeArray<float4> blocks = new NativeArray<float4>(val2.x * val2.y, (Allocator)3, (NativeArrayOptions)1);
		AverageBlocksJob averageBlocksJob = new AverageBlocksJob
		{
			pixels = pixels2,
			size = val,
			blocks = blocks,
			blockCount = val2
		};
		JobHandle val3 = default;
		JobHandle val4 = IJobExtensions.Schedule<AverageBlocksJob>(averageBlocksJob, val3);
		val3 = IJobParallelForExtensions.Schedule<StretchBlocksJob>(new StretchBlocksJob
		{
			blocks = blocks,
			blockCount = val2,
			pixels = pixels2,
			size = val
		}, pixels2.Length, 4096, val4);
		val3.Complete();
		pixels2.CopyTo(pixels);
		pixels2.Dispose();
		blocks.Dispose();
		texture.SetPixels32(pixels);
		texture.Apply(true);
	}
}
