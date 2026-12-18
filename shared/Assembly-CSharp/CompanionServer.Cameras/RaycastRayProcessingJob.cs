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

	[NativeDisableParallelForRestriction]
	public NativeArray<int> foundPlayersIndex;

	[NativeDisableParallelForRestriction]
	public NativeArray<EntityId> foundPlayers;

	public void Execute(int index)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02df: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0360: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0339: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0209: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		RaycastCommand val = raycastCommands[index * 2];
		if (val.distance <= 0f)
		{
			outputs[index] = 67043328;
			return;
		}
		ref RaycastHit reference = ref BurstUtil.GetReadonly<RaycastHit>(ref raycastHits, index * 2);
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
			val = raycastCommands[index * 2];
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
				val = raycastCommands[index * 2];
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
		ref RaycastHit reference2 = ref BurstUtil.GetReadonly<RaycastHit>(ref raycastHits, index * 2 + 1);
		EntityId colliderId2 = reference2.GetColliderId();
		if (colliderId2 != EntityId.None)
		{
			val2 = reference2;
			if (val2.distance < num3)
			{
				int num10 = Interlocked.Increment(ref BurstUtil.Get<int>(ref foundPlayersIndex, 0));
				if (num10 <= foundPlayers.Length)
				{
					foundPlayers[num10 - 1] = colliderId2;
				}
			}
		}
		float num11 = math.clamp(num3 / farPlane, 0f, 1f);
		float num12 = math.max(math.dot(cameraForward, val4), 0f);
		int num13 = (int)(num11 * 1023f + 0.5f);
		int num14 = (int)(num12 * 63f + 0.5f);
		outputs[index] = (num13 << 16) | (num14 << 8) | b;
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
