using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace CompanionServer.Cameras;

[BurstCompile]
public struct RaycastSamplePositionsJob : IJob
{
	public const int TileWidth = 4;

	public const int TileHeight = 5;

	public const int Phases = 20;

	private static readonly int[] PhaseX = new int[20]
	{
		0, 2, 2, 0, 1, 3, 1, 3, 1, 3,
		0, 2, 1, 3, 0, 2, 0, 1, 2, 3
	};

	private static readonly int[] PhaseY = new int[20]
	{
		0, 2, 0, 2, 1, 1, 3, 3, 0, 0,
		1, 1, 2, 2, 3, 3, 4, 4, 4, 4
	};

	public int2 res;

	public NativeArray<int2> positions;

	public static int TilesX(int width)
	{
		return (width + 4 - 1) / 4;
	}

	public static int TilesPerPhase(int width, int height)
	{
		return TilesX(width) * ((height + 5 - 1) / 5);
	}

	public void Execute()
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		int num = TilesX(res.x);
		int num2 = TilesPerPhase(res.x, res.y);
		int num3 = 0;
		for (int i = 0; i < 20; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				int2 val = new int2(j % num * 4 + PhaseX[i], j / num * 5 + PhaseY[i]);
				positions[num3++] = (int2)((val.x < res.x && val.y < res.y) ? val : new int2(-1, -1));
			}
		}
	}
}
