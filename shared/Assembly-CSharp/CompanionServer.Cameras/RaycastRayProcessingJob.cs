using System.Threading;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace CompanionServer.Cameras;

[BurstCompile]
public struct RaycastRayProcessingJob : IJobParallelFor
{
	public const byte WaterMaterialIndex = 2;

	public float3 cameraForward;

	public float farPlane;

	public bool oceanEnabled;

	public float oceanLevel;

	public int oceanTopologyMask;

	public int topologyRes;

	public float2 topologyOrigin;

	public float2 topologyOneOverSize;

	[ReadOnly]
	public ReadOnly<int> topology;

	[ReadOnly]
	public NativeArray<RaycastCommand> raycastCommands;

	[ReadOnly]
	public NativeArray<RaycastHit> raycastHits;

	[ReadOnly]
	public NativeArray<EntityId> colliderIds;

	[ReadOnly]
	public NativeArray<byte> colliderMaterials;

	[WriteOnly]
	[NativeMatchesParallelForLength]
	public NativeArray<int> outputs;

	[NativeDisableParallelForRestriction]
	public NativeArray<int> foundCollidersIndex;

	[NativeDisableParallelForRestriction]
	public NativeArray<EntityId> foundColliders;

	public void Execute(int index)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02de: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_018d: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		RaycastCommand val = raycastCommands[index];
		if (val.distance <= 0f)
		{
			outputs[index] = 67043328;
			return;
		}
		ref RaycastHit reference = ref BurstUtil.GetReadonly<RaycastHit>(ref raycastHits, index);
		EntityId colliderId = reference.GetColliderId();
		bool flag = colliderId != EntityId.None;
		byte b = 0;
		if (flag)
		{
			int num = Interlocked.Increment(ref BurstUtil.Get<int>(ref foundCollidersIndex, 0));
			if (num <= foundColliders.Length)
			{
				foundColliders[num - 1] = colliderId;
			}
			int num2 = BinarySearch(colliderIds, colliderId);
			if (num2 >= 0)
			{
				b = colliderMaterials[num2];
			}
		}
		float distance;
		RaycastHit val2;
		if (!flag)
		{
			distance = farPlane;
		}
		else
		{
			val2 = reference;
			distance = val2.distance;
		}
		float num3 = distance;
		float3 val3;
		if (!flag)
		{
			val3 = float3.zero;
		}
		else
		{
			val2 = reference;
			val3 = float3.op_Implicit(val2.normal);
		}
		float3 val4 = val3;
		if (oceanEnabled)
		{
			val = raycastCommands[index];
			float3 val5 = float3.op_Implicit(val.from);
			float num4 = -1f;
			float3 val6 = float3.zero;
			if (flag)
			{
				val2 = reference;
				float3 val7 = float3.op_Implicit(val2.point);
				if (val5.y > oceanLevel && val7.y < oceanLevel)
				{
					float num5 = (val5.y - oceanLevel) / (val5.y - val7.y);
					val2 = reference;
					num4 = val2.distance * num5;
					val6 = math.lerp(val5, val7, num5);
				}
			}
			else
			{
				val = raycastCommands[index];
				float3 val8 = float3.op_Implicit(val.direction);
				if (val5.y > oceanLevel && val8.y < 0f)
				{
					float num6 = (oceanLevel - val5.y) / val8.y;
					if (num6 < farPlane)
					{
						num4 = num6;
						val6 = val5 + val8 * num6;
					}
				}
			}
			if (num4 >= 0f)
			{
				int num7 = topologyRes - 1;
				int num8 = math.clamp((int)((val6.x - topologyOrigin.x) * topologyOneOverSize.x * (float)topologyRes), 0, num7);
				int num9 = math.clamp((int)((val6.z - topologyOrigin.y) * topologyOneOverSize.y * (float)topologyRes), 0, num7);
				if ((topology[num9 * topologyRes + num8] & oceanTopologyMask) != 0)
				{
					b = 2;
					num3 = num4;
					val4 = new float3(0f, 1f, 0f);
				}
			}
		}
		float num10 = math.clamp(num3 / farPlane, 0f, 1f);
		float num11 = math.max(math.dot(cameraForward, val4), 0f);
		int num12 = (int)(num10 * 1023f + 0.5f);
		int num13 = (int)(num11 * 63f + 0.5f);
		outputs[index] = (num12 << 16) | (num13 << 8) | b;
	}

	private static int BinarySearch(NativeArray<EntityId> haystack, EntityId needle)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		int num2 = haystack.Length - 1;
		while (num <= num2)
		{
			int num3 = num + (num2 - num) / 2;
			int num4 = Compare(haystack[num3], needle);
			if (num4 == 0)
			{
				return num3;
			}
			if (num4 < 0)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3 - 1;
			}
		}
		return ~num;
	}

	private static int Compare(EntityId x, EntityId y)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return x.CompareTo(y);
	}
}
