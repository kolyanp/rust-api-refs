using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace CompanionServer.Cameras;

[BurstCompile]
public struct RaycastBufferSetupJob : IJob
{
	public NativeArray<EntityId> colliderIds;

	public NativeArray<byte> colliderMaterials;

	public void Execute()
	{
		if (colliderIds.Length > 1)
		{
			SortByAscending(ref colliderIds, ref colliderMaterials, 0, colliderIds.Length - 1);
		}
	}

	private static void SortByAscending(ref NativeArray<EntityId> colliderIds, ref NativeArray<byte> colliderMaterials, int leftIndex, int rightIndex)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		int num = leftIndex;
		int num2 = rightIndex;
		EntityId val = colliderIds[leftIndex];
		while (num <= num2)
		{
			EntityId val2;
			while (true)
			{
				val2 = colliderIds[num];
				if (val2.CompareTo(val) < 0)
				{
					num++;
					continue;
				}
				break;
			}
			while (true)
			{
				val2 = colliderIds[num2];
				if (val2.CompareTo(val) <= 0)
				{
					break;
				}
				num2--;
			}
			if (num <= num2)
			{
				int num3 = num;
				int num4 = num2;
				val2 = colliderIds[num2];
				EntityId val3 = colliderIds[num];
				EntityId val4 = (colliderIds[num3] = val2);
				val4 = (colliderIds[num4] = val3);
				num4 = num;
				num3 = num2;
				byte b = colliderMaterials[num2];
				byte b2 = colliderMaterials[num];
				byte b3 = (colliderMaterials[num4] = b);
				b3 = (colliderMaterials[num3] = b2);
				num++;
				num2--;
			}
		}
		if (leftIndex < num2)
		{
			SortByAscending(ref colliderIds, ref colliderMaterials, leftIndex, num2);
		}
		if (num < rightIndex)
		{
			SortByAscending(ref colliderIds, ref colliderMaterials, num, rightIndex);
		}
	}
}
