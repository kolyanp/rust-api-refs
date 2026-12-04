using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

public static class SDFMath
{
	public static void EigenDecomposition(float3x3 A, out float3x3 V, out float3 D)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		V = float3x3.identity;
		for (int i = 0; i < 32; i++)
		{
			float num = math.abs(A.c1.x);
			float num2 = math.abs(A.c2.x);
			float num3 = math.abs(A.c2.y);
			int num4;
			int num5;
			if (num > num2 && num > num3)
			{
				num4 = 0;
				num5 = 1;
			}
			else if (num2 > num3)
			{
				num4 = 0;
				num5 = 2;
			}
			else
			{
				num4 = 1;
				num5 = 2;
			}
			if (math.abs(A[num4][num5]) < 1E-10f)
			{
				break;
			}
			float num6 = A[num4][num4];
			float num7 = A[num5][num5];
			float num8 = A[num4][num5];
			float num9 = 0.5f * math.atan2(2f * num8, num6 - num7);
			float num10 = math.cos(num9);
			float num11 = math.sin(num9);
			float3x3 identity = float3x3.identity;
			identity[num4][num4] = num10;
			identity[num5][num5] = num10;
			identity[num4][num5] = num11;
			identity[num5][num4] = 0f - num11;
			A = math.mul(math.transpose(identity), math.mul(A, identity));
			V = math.mul(V, identity);
		}
		D = new float3(A.c0.x, A.c1.y, A.c2.z);
	}
}
