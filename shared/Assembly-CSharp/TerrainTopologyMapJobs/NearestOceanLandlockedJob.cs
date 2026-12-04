using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace TerrainTopologyMapJobs;

[BurstCompile]
public struct NearestOceanLandlockedJob : IJob
{
	public NativeArray<bool> Landlocked;

	public NativeReference<int> EdgeOceanCount;

	public NativeArray<bool> Reached;

	public NativeArray<int> Queue;

	[ReadOnly]
	public NativeArray<int> Data;

	[ReadOnly]
	public int Res;

	public void Execute()
	{
		int num = Res * Res;
		int num2 = 0;
		int tail = 0;
		for (int i = 0; i < Res; i++)
		{
			FloodSea(i, ref tail);
			FloodSea((Res - 1) * Res + i, ref tail);
			FloodSea(i * Res, ref tail);
			FloodSea(i * Res + Res - 1, ref tail);
		}
		EdgeOceanCount.Value = tail;
		if (tail == 0)
		{
			return;
		}
		while (num2 < tail)
		{
			int num3 = Queue[num2++];
			int num4 = num3 % Res;
			int num5 = num3 / Res;
			if (num4 > 0)
			{
				FloodSea(num3 - 1, ref tail);
			}
			if (num4 < Res - 1)
			{
				FloodSea(num3 + 1, ref tail);
			}
			if (num5 > 0)
			{
				FloodSea(num3 - Res, ref tail);
			}
			if (num5 < Res - 1)
			{
				FloodSea(num3 + Res, ref tail);
			}
		}
		for (int j = 0; j < num; j++)
		{
			if ((Data[j] & 0x80) != 0)
			{
				Claim(j, isLandlocked: true, ref tail);
			}
		}
		num2 = 0;
		while (num2 < tail)
		{
			int num6 = Queue[num2++];
			int num7 = num6 % Res;
			int num8 = num6 / Res;
			if (num7 > 0)
			{
				Claim(num6 - 1, Landlocked[num6], ref tail);
			}
			if (num7 < Res - 1)
			{
				Claim(num6 + 1, Landlocked[num6], ref tail);
			}
			if (num8 > 0)
			{
				Claim(num6 - Res, Landlocked[num6], ref tail);
			}
			if (num8 < Res - 1)
			{
				Claim(num6 + Res, Landlocked[num6], ref tail);
			}
		}
	}

	private void FloodSea(int index, ref int tail)
	{
		if (!Reached[index] && (Data[index] & 0x80) != 0)
		{
			Reached[index] = true;
			Queue[tail++] = index;
		}
	}

	private void Claim(int index, bool isLandlocked, ref int tail)
	{
		if (!Reached[index])
		{
			Reached[index] = true;
			Landlocked[index] = isLandlocked;
			Queue[tail++] = index;
		}
	}
}
