using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace CompanionServer.Cameras;

[BurstCompile]
public struct RaycastColliderProcessingJob : IJob
{
	public NativeArray<int> foundCollidersLength;

	public NativeArray<EntityId> foundColliders;

	public NativeArray<int> foundPlayersLength;

	public NativeArray<EntityId> foundPlayers;

	public void Execute()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		SortByHits(foundCollidersLength, foundColliders);
		SortByHits(foundPlayersLength, foundPlayers);
	}

	private static void SortByHits(NativeArray<int> foundLength, NativeArray<EntityId> found)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		int num = math.min(foundLength[0], found.Length);
		if (num <= 1)
		{
			return;
		}
		SortAscending(ref found, 0, num - 1);
		NativeArray<int> counts = new NativeArray<int>(num, (Allocator)2, (NativeArrayOptions)0);
		int num2 = 0;
		int i = 0;
		while (i < num)
		{
			EntityId val = found[i];
			int num3 = 0;
			for (; i < num && found[i] == val; i++)
			{
				num3++;
			}
			found[num2] = val;
			counts[num2] = num3;
			num2++;
		}
		SortByDescending(ref found, ref counts, 0, num2 - 1);
		counts.Dispose();
		foundLength[0] = num2;
	}

	private static void SortByDescending(ref NativeArray<EntityId> colliders, ref NativeArray<int> counts, int leftIndex, int rightIndex)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		int i = leftIndex;
		int num = rightIndex;
		int num2 = counts[leftIndex];
		while (i <= num)
		{
			for (; counts[i] > num2; i++)
			{
			}
			while (counts[num] < num2)
			{
				num--;
			}
			if (i <= num)
			{
				int num3 = i;
				int num4 = num;
				EntityId val = colliders[num];
				EntityId val2 = colliders[i];
				EntityId val3 = (colliders[num3] = val);
				val3 = (colliders[num4] = val2);
				num4 = i;
				num3 = num;
				int num5 = counts[num];
				int num6 = counts[i];
				int num7 = (counts[num4] = num5);
				num7 = (counts[num3] = num6);
				i++;
				num--;
			}
		}
		if (leftIndex < num)
		{
			SortByDescending(ref colliders, ref counts, leftIndex, num);
		}
		if (i < rightIndex)
		{
			SortByDescending(ref colliders, ref counts, i, rightIndex);
		}
	}

	private static void SortAscending(ref NativeArray<EntityId> array, int leftIndex, int rightIndex)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		int num = leftIndex;
		int num2 = rightIndex;
		EntityId val = array[leftIndex];
		while (num <= num2)
		{
			EntityId val2;
			while (true)
			{
				val2 = array[num];
				if (val2.CompareTo(val) < 0)
				{
					num++;
					continue;
				}
				break;
			}
			while (true)
			{
				val2 = array[num2];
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
				val2 = array[num2];
				EntityId val3 = array[num];
				EntityId val4 = (array[num3] = val2);
				val4 = (array[num4] = val3);
				num++;
				num2--;
			}
		}
		if (leftIndex < num2)
		{
			SortAscending(ref array, leftIndex, num2);
		}
		if (num < rightIndex)
		{
			SortAscending(ref array, num, rightIndex);
		}
	}
}
