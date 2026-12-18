using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace CompanionServer.Cameras;

[BurstCompile]
public struct RaycastRaySetupJob : IJobParallelFor
{
	public float2 res;

	public float2 halfRes;

	public float aspectRatio;

	public float worldHeight;

	public float3 cameraPos;

	public quaternion cameraRot;

	public float nearPlane;

	public float farPlane;

	public int layerMask;

	public int playerLayerMask;

	public float playerDistance;

	public int sampleOffset;

	public float sampleJitter;

	public uint jitterSeed;

	[ReadOnly]
	public NativeArray<int2> samplePositions;

	[WriteOnly]
	[NativeDisableParallelForRestriction]
	public NativeArray<RaycastCommand> raycastCommands;

	public static float2 Jitter(uint slot, uint seed, float jitter)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		uint num = (uint)((int)slot * -1640531535) ^ seed;
		num ^= num >> 16;
		num *= 2246822507u;
		num ^= num >> 13;
		num *= 3266489909u;
		num ^= num >> 16;
		return (new float2((float)(num & 0xFFFF), (float)(num >> 16)) / 65536f - 0.5f) * (2f * jitter);
	}

	public static QueryParameters Query(int layerMask)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		return new QueryParameters(layerMask, false, (QueryTriggerInteraction)1, false);
	}

	public void Execute(int index)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		int num;
		for (num = sampleOffset + index; num >= samplePositions.Length; num -= samplePositions.Length)
		{
		}
		QueryParameters val = Query(layerMask);
		QueryParameters val2 = Query(playerLayerMask);
		int2 val3 = samplePositions[num];
		if (val3.x < 0)
		{
			float3 val4 = math.mul(cameraRot, new float3(0f, 0f, 1f));
			raycastCommands[index * 2] = new RaycastCommand(float3.op_Implicit(cameraPos), float3.op_Implicit(val4), val, 0f);
			raycastCommands[index * 2 + 1] = new RaycastCommand(float3.op_Implicit(cameraPos), float3.op_Implicit(val4), val2, 0f);
			return;
		}
		float2 val5 = (float2.op_Implicit(val3) + Jitter((uint)num, jitterSeed, sampleJitter) - halfRes) / res;
		float3 val6 = new float3(val5.x * worldHeight * aspectRatio, val5.y * worldHeight, 1f);
		float3 val7 = math.mul(cameraRot, val6);
		float3 val8 = cameraPos + val7 * nearPlane;
		float3 val9 = math.normalize(val7);
		raycastCommands[index * 2] = new RaycastCommand(float3.op_Implicit(val8), float3.op_Implicit(val9), val, farPlane);
		raycastCommands[index * 2 + 1] = new RaycastCommand(float3.op_Implicit(val8), float3.op_Implicit(val9), val2, playerDistance);
	}
}
