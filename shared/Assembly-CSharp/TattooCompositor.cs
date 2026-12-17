using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

[BurstCompile]
public static class TattooCompositor
{
	public class AgedBase : IDisposable
	{
		private NativeArray<Color32> argb;

		private Nullable readback;

		private readonly Texture2D baseTexture;

		private readonly float fade;

		private readonly Material skinMaterial;

		public AgedBase(NativeArray<Color32> argb, Texture2D baseTexture = null, float fade = 0f, Material skinMaterial = null)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			this.argb = argb;
			this.baseTexture = baseTexture;
			this.fade = fade;
			this.skinMaterial = skinMaterial;
		}

		public void ReadBack(RenderTexture target)
		{
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			readback = AsyncGPUReadback.Request((Texture)(object)target, 0, (Action<AsyncGPUReadbackRequest>)((AsyncGPUReadbackRequest request) =>
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				Receive(request);
				RenderTexture.ReleaseTemporary(target);
			}));
		}

		public NativeArray<Color32> Complete()
		{
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			Nullable val = readback;
			if (val.HasValue)
			{
				AsyncGPUReadbackRequest valueOrDefault = val.GetValueOrDefault();
				valueOrDefault.WaitForCompletion();
				Receive(valueOrDefault);
			}
			return argb;
		}

		private void Receive(AsyncGPUReadbackRequest request)
		{
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_0056: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			if (readback.HasValue && argb.IsCreated)
			{
				readback = null;
				if (request.hasError)
				{
					AgeOnCpu(baseTexture, fade, skinMaterial, argb);
				}
				else
				{
					request.GetData<Color32>(0).CopyTo(argb);
				}
			}
		}

		public void Dispose()
		{
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			if (argb.IsCreated)
			{
				Complete();
				argb.Dispose();
			}
		}
	}

	private struct InkAgeing
	{
		public float3 color;

		public float tint;

		public float desaturation;

		public float rampStart;

		public float rampEnd;

		public static InkAgeing FromMaterial(Material skinMaterial)
		{
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)skinMaterial == (Object)null)
			{
				return default;
			}
			Color val = skinMaterial.GetColor("_TattooAgedInkColor");
			Color linear = val.linear;
			return new InkAgeing
			{
				color = new float3(linear.r, linear.g, linear.b),
				tint = skinMaterial.GetFloat("_TattooAgedInkTint"),
				desaturation = skinMaterial.GetFloat("_TattooAgedInkDesaturation"),
				rampStart = skinMaterial.GetFloat("_TattooAgedInkRampStart"),
				rampEnd = skinMaterial.GetFloat("_TattooAgedInkRampEnd")
			};
		}

		public float3 Apply(float3 ink, float fade)
		{
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_005b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_0075: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_007c: Unknown result type (might be due to invalid IL or missing references)
			//IL_007d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0084: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			float num = math.smoothstep(rampStart, math.max(rampEnd, rampStart + 0.001f), fade);
			float3 val = math.lerp(ink, float3.op_Implicit(math.dot(ink, new float3(0.2126f, 0.7152f, 0.0722f))), desaturation);
			float3 val2 = 1f - (1f - val) * (1f - color);
			return math.lerp(ink, math.lerp(val, val2, tint), num);
		}
	}

	[BurstCompile]
	private struct IsEmptyJob : IJob
	{
		[ReadOnly]
		public NativeArray<Color32> rgba;

		[WriteOnly]
		public NativeArray<bool> empty;

		public void Execute()
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			empty[0] = true;
			for (int i = 0; i < rgba.Length; i++)
			{
				if (rgba[i].a > 5)
				{
					empty[0] = false;
					break;
				}
			}
		}
	}

	[BurstCompile]
	private struct PremultiplyJob : IJobParallelFor
	{
		[ReadOnly]
		public NativeArray<Color32> baseArgb;

		[WriteOnly]
		public NativeArray<float4> premultiplied;

		public void Execute(int index)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			Color32 val = baseArgb[index];
			float num = (float)(int)val.r / 255f;
			premultiplied[index] = new float4((float)(int)val.g / 255f * num, (float)(int)val.b / 255f * num, (float)(int)val.a / 255f * num, num);
		}
	}

	[BurstCompile]
	private struct AgeJob : IJobParallelFor
	{
		[ReadOnly]
		public NativeArray<float4> premultiplied;

		[WriteOnly]
		public NativeArray<Color32> agedArgb;

		public int2 size;

		public float fade;

		public bool blur;

		public bool highSamples;

		public float radius;

		public InkAgeing inkAgeing;

		public void Execute(int index)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0056: Unknown result type (might be due to invalid IL or missing references)
			//IL_005b: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_0085: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00de: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
			float4 val = premultiplied[index];
			float4 val2 = (blur ? SampleSpread(new float2((float)(index % size.x), (float)(index / size.x))) : val);
			float4 val3 = math.lerp(val, val2, fade);
			float3 val4 = LinearToGamma(inkAgeing.Apply(GammaToLinear(val3.xyz / math.max(val3.w, 0.001f)), fade));
			float num = val3.w * (1f - fade);
			agedArgb[index] = new Color32((byte)math.round(num * 255f), (byte)math.round(math.saturate(val4.x) * 255f), (byte)math.round(math.saturate(val4.y) * 255f), (byte)math.round(math.saturate(val4.z) * 255f));
		}

		private float4 SampleSpread(float2 texel)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0061: Unknown result type (might be due to invalid IL or missing references)
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_007f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0084: Unknown result type (might be due to invalid IL or missing references)
			//IL_0089: Unknown result type (might be due to invalid IL or missing references)
			//IL_008e: Unknown result type (might be due to invalid IL or missing references)
			//IL_008f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0091: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_010a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0115: Unknown result type (might be due to invalid IL or missing references)
			//IL_011a: Unknown result type (might be due to invalid IL or missing references)
			//IL_011f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0124: Unknown result type (might be due to invalid IL or missing references)
			//IL_0129: Unknown result type (might be due to invalid IL or missing references)
			//IL_012a: Unknown result type (might be due to invalid IL or missing references)
			//IL_012c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0137: Unknown result type (might be due to invalid IL or missing references)
			//IL_0142: Unknown result type (might be due to invalid IL or missing references)
			//IL_0147: Unknown result type (might be due to invalid IL or missing references)
			//IL_014c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0151: Unknown result type (might be due to invalid IL or missing references)
			//IL_0156: Unknown result type (might be due to invalid IL or missing references)
			//IL_0157: Unknown result type (might be due to invalid IL or missing references)
			//IL_0159: Unknown result type (might be due to invalid IL or missing references)
			//IL_0164: Unknown result type (might be due to invalid IL or missing references)
			//IL_016f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0174: Unknown result type (might be due to invalid IL or missing references)
			//IL_0179: Unknown result type (might be due to invalid IL or missing references)
			//IL_017e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0183: Unknown result type (might be due to invalid IL or missing references)
			//IL_0184: Unknown result type (might be due to invalid IL or missing references)
			//IL_018a: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
			float4 val = SampleBilinear(texel);
			val += SampleBilinear(texel + new float2(0.707f, 0.707f) * radius);
			val += SampleBilinear(texel - new float2(0.707f, 0.707f) * radius);
			val += SampleBilinear(texel + new float2(0.707f, -0.707f) * radius);
			val += SampleBilinear(texel - new float2(0.707f, -0.707f) * radius);
			if (!highSamples)
			{
				return val / 5f;
			}
			val += SampleBilinear(texel + new float2(0.5f, 0f) * radius);
			val += SampleBilinear(texel - new float2(0.5f, 0f) * radius);
			val += SampleBilinear(texel + new float2(0f, 0.5f) * radius);
			val += SampleBilinear(texel - new float2(0f, 0.5f) * radius);
			return val / 9f;
		}

		private float4 SampleBilinear(float2 texel)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_003e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_0046: Unknown result type (might be due to invalid IL or missing references)
			//IL_004b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_0069: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0094: Unknown result type (might be due to invalid IL or missing references)
			//IL_0099: Unknown result type (might be due to invalid IL or missing references)
			//IL_009f: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
			texel = math.clamp(texel, float2.op_Implicit(0), float2.op_Implicit(size - 1));
			int2 val = (int2)math.floor(texel);
			int2 val2 = math.min(val + 1, size - 1);
			float2 val3 = texel - float2.op_Implicit(val);
			float4 val4 = math.lerp(premultiplied[val.y * size.x + val.x], premultiplied[val.y * size.x + val2.x], val3.x);
			float4 val5 = math.lerp(premultiplied[val2.y * size.x + val.x], premultiplied[val2.y * size.x + val2.x], val3.x);
			return math.lerp(val4, val5, val3.y);
		}

		private static float3 GammaToLinear(float3 color)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			return math.select(math.pow((color + 0.055f) / 1.055f, float3.op_Implicit(2.4f)), color / 12.92f, color <= 0.04045f);
		}

		private static float3 LinearToGamma(float3 color)
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			return math.select(1.055f * math.pow(color, float3.op_Implicit(5f / 12f)) - 0.055f, color * 12.92f, color <= 0.0031308f);
		}
	}

	[BurstCompile]
	private struct MergeJob : IJobParallelFor
	{
		[ReadOnly]
		public NativeArray<Color32> baseArgb;

		[ReadOnly]
		public NativeArray<Color32> paintRgba;

		[ReadOnly]
		public NativeArray<Color32> restoreRgba;

		[ReadOnly]
		public NativeArray<byte> restoreMask;

		[WriteOnly]
		public NativeArray<Color32> outputRgba;

		private const float PaintRounding = 5f;

		public void Execute(int index)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0069: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			Color32 val = baseArgb[index];
			Color32 val2 = paintRgba[index];
			float num = (float)(int)val.r / 255f * (1f - GetRestored(index, val2.a));
			float num2 = (float)(int)val2.a / 255f;
			float num3 = num2 + num * (1f - num2);
			if (num3 <= 0f)
			{
				outputRgba[index] = default;
				return;
			}
			float num4 = num2 / num3;
			float num5 = num * (1f - num2) / num3;
			outputRgba[index] = new Color32((byte)math.round((float)(int)val2.r * num4 + (float)(int)val.g * num5), (byte)math.round((float)(int)val2.g * num4 + (float)(int)val.b * num5), (byte)math.round((float)(int)val2.b * num4 + (float)(int)val.a * num5), (byte)math.round(num3 * 255f));
		}

		private float GetRestored(int index, byte paintAlpha)
		{
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			return math.min((float)(int)restoreMask[index] / 255f, ((float)(int)paintAlpha + 5f) / math.max((float)(int)restoreRgba[index].a, 1f));
		}
	}

	[BurstCompile]
	private struct RestoreSourceJob : IJobParallelFor
	{
		[ReadOnly]
		public NativeArray<Color32> baseArgb;

		[WriteOnly]
		public NativeArray<Color32> restoreRgba;

		public void Execute(int index)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			Color32 val = baseArgb[index];
			restoreRgba[index] = new Color32(val.g, val.b, val.a, val.r);
		}
	}

	private const string SpreadLowKeyword = "_TATTOOIRRITATIONSPREAD_LOW";

	private const string SpreadHighKeyword = "_TATTOOIRRITATIONSPREAD_HIGH";

	private static readonly int SpreadRadiusId = Shader.PropertyToID("_TattooIrritationSpreadRadius");

	private static readonly int FadeId = Shader.PropertyToID("_TattooFade");

	private static Material ageMaterial;

	public static AgedBase BuildAgedBase(Texture2D baseTexture, float fade, int width, int height, Material skinMaterial, Shader ageShader)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Expected Obj, but got Unknown
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		NativeArray<Color32> val = new NativeArray<Color32>(width * height, (Allocator)4, (NativeArrayOptions)1);
		if (!HasMatchingBase(baseTexture, width, height))
		{
			return new AgedBase(val);
		}
		if (fade <= 0f)
		{
			val.CopyFrom(baseTexture.GetPixelData<Color32>(0));
			return new AgedBase(val);
		}
		if ((Object)(object)ageShader == (Object)null || !SystemInfo.supportsAsyncGPUReadback)
		{
			AgeOnCpu(baseTexture, fade, skinMaterial, val);
			return new AgedBase(val);
		}
		if ((Object)(object)ageMaterial == (Object)null || (Object)(object)ageMaterial.shader != (Object)(object)ageShader)
		{
			ageMaterial = new Material(ageShader);
		}
		if ((Object)(object)skinMaterial != (Object)null)
		{
			ageMaterial.CopyMatchingPropertiesFromMaterial(skinMaterial);
		}
		ageMaterial.SetFloat(FadeId, fade);
		SetKeyword(ageMaterial, "_TATTOOIRRITATIONSPREAD_LOW", HasKeyword(skinMaterial, "_TATTOOIRRITATIONSPREAD_LOW"));
		SetKeyword(ageMaterial, "_TATTOOIRRITATIONSPREAD_HIGH", HasKeyword(skinMaterial, "_TATTOOIRRITATIONSPREAD_HIGH"));
		RenderTexture temporary = RenderTexture.GetTemporary(width, height, 0, (RenderTextureFormat)0, (RenderTextureReadWrite)1);
		Graphics.Blit((Texture)(object)baseTexture, temporary, ageMaterial);
		AgedBase agedBase = new AgedBase(val, baseTexture, fade, skinMaterial);
		agedBase.ReadBack(temporary);
		return agedBase;
	}

	private static void AgeOnCpu(Texture2D baseTexture, float fade, Material skinMaterial, NativeArray<Color32> agedBase)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		int width = ((Texture)baseTexture).width;
		int height = ((Texture)baseTexture).height;
		bool flag = HasKeyword(skinMaterial, "_TATTOOIRRITATIONSPREAD_HIGH");
		NativeArray<float4> premultiplied = new NativeArray<float4>(width * height, (Allocator)3, (NativeArrayOptions)0);
		PremultiplyJob premultiplyJob = new PremultiplyJob
		{
			baseArgb = baseTexture.GetPixelData<Color32>(0),
			premultiplied = premultiplied
		};
		int num = width * height;
		JobHandle val = default;
		JobHandle val2 = IJobParallelForExtensions.Schedule<PremultiplyJob>(premultiplyJob, num, 1024, val);
		val = IJobParallelForExtensions.Schedule<AgeJob>(new AgeJob
		{
			premultiplied = premultiplied,
			agedArgb = agedBase,
			size = new int2(width, height),
			fade = fade,
			blur = (flag || HasKeyword(skinMaterial, "_TATTOOIRRITATIONSPREAD_LOW")),
			highSamples = flag,
			radius = GetSpreadRadius(skinMaterial),
			inkAgeing = InkAgeing.FromMaterial(skinMaterial)
		}, width * height, 1024, val2);
		val.Complete();
		premultiplied.Dispose();
	}

	private static bool HasKeyword(Material material, string keyword)
	{
		if ((Object)(object)material != (Object)null)
		{
			return material.IsKeywordEnabled(keyword);
		}
		return false;
	}

	private static float GetSpreadRadius(Material skinMaterial)
	{
		if (!((Object)(object)skinMaterial != (Object)null))
		{
			return 0f;
		}
		return skinMaterial.GetFloat(SpreadRadiusId);
	}

	private static void SetKeyword(Material material, string keyword, bool enabled)
	{
		if (enabled)
		{
			material.EnableKeyword(keyword);
		}
		else
		{
			material.DisableKeyword(keyword);
		}
	}

	public static byte[] MergeToPng(NativeArray<Color32> agedBaseArgb, Texture2D paintTexture, NativeArray<Color32> restoreSource, Texture2D restoreMask)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		NativeArray<Color32> mergedRgba = Merge(agedBaseArgb, paintTexture, restoreSource, restoreMask);
		byte[] result = EncodeToPng(mergedRgba, ((Texture)paintTexture).width, ((Texture)paintTexture).height);
		if (mergedRgba.IsCreated)
		{
			mergedRgba.Dispose();
		}
		return result;
	}

	public static NativeArray<Color32> Merge(NativeArray<Color32> agedBaseArgb, Texture2D paintTexture, NativeArray<Color32> restoreSource, Texture2D restoreMask)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		NativeArray<Color32> pixelData = paintTexture.GetPixelData<Color32>(0);
		NativeArray<Color32> val = new NativeArray<Color32>(agedBaseArgb.Length, (Allocator)4, (NativeArrayOptions)0);
		NativeArray<bool> empty = new NativeArray<bool>(1, (Allocator)3, (NativeArrayOptions)1);
		MergeJob mergeJob = new MergeJob
		{
			baseArgb = agedBaseArgb,
			paintRgba = pixelData,
			restoreRgba = (restoreSource.IsCreated ? restoreSource : pixelData),
			restoreMask = restoreMask.GetPixelData<byte>(0),
			outputRgba = val
		};
		int length = val.Length;
		JobHandle val2 = default;
		JobHandle val3 = IJobParallelForExtensions.Schedule<MergeJob>(mergeJob, length, 1024, val2);
		val2 = IJobExtensions.Schedule<IsEmptyJob>(new IsEmptyJob
		{
			rgba = val,
			empty = empty
		}, val3);
		val2.Complete();
		if (empty[0])
		{
			val.Dispose();
		}
		empty.Dispose();
		return val;
	}

	public static byte[] EncodeToPng(NativeArray<Color32> mergedRgba, int width, int height)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		if (!mergedRgba.IsCreated)
		{
			return Array.Empty<byte>();
		}
		if (mergedRgba.Length != width * height)
		{
			throw new ArgumentException("Tattoo size doesn't match its pixels");
		}
		NativeArray<byte> val = ImageConversion.EncodeNativeArrayToPNG<Color32>(mergedRgba, (GraphicsFormat)4, (uint)width, (uint)height, 0u);
		try
		{
			if (!val.IsCreated)
			{
				throw new InvalidOperationException("Couldn't encode the tattoo");
			}
			return val.ToArray();
		}
		finally
		{
			((IDisposable)val/*cast due to constrained. prefix*/).Dispose();
		}
	}

	public static NativeArray<Color32> BuildRestoreSource(Texture2D baseTexture, int width, int height)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		NativeArray<Color32> val = new NativeArray<Color32>(width * height, (Allocator)4, (NativeArrayOptions)1);
		if (!HasMatchingBase(baseTexture, width, height))
		{
			return val;
		}
		RestoreSourceJob restoreSourceJob = new RestoreSourceJob
		{
			baseArgb = baseTexture.GetPixelData<Color32>(0),
			restoreRgba = val
		};
		int length = val.Length;
		JobHandle val2 = default;
		val2 = IJobParallelForExtensions.Schedule<RestoreSourceJob>(restoreSourceJob, length, 1024, val2);
		val2.Complete();
		return val;
	}

	private static bool HasMatchingBase(Texture2D baseTexture, int width, int height)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Invalid comparison between Unknown and I4
		if ((Object)(object)baseTexture != (Object)null && (int)baseTexture.format == 5 && ((Texture)baseTexture).width == width)
		{
			return ((Texture)baseTexture).height == height;
		}
		return false;
	}
}
