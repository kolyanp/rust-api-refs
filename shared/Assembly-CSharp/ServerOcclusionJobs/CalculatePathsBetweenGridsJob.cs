using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace ServerOcclusionJobs;

[BurstCompile(/*Could not decode attribute arguments.*/)]
public struct CalculatePathsBetweenGridsJob : IJobParallelForBatch
{
	public ReadOnly<ServerOcclusion.GridPath> Paths;

	public NativeArray<bool> PathsBlocked;

	public GridDefinition Grid;

	public int BlockedGridThreshold;

	public int NeighbourThreshold;

	public bool UseNeighbourThresholds;

	public void Execute(int startIndex, int count)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		for (int i = startIndex; i < startIndex + count; i++)
		{
			var (subGrid3, subGrid4) = Paths[i];
			int3 val = new int3(subGrid3.x, subGrid3.y, subGrid3.z);
			int3 to = new int3(subGrid4.x, subGrid4.y, subGrid4.z);
			PathsBlocked[i] = Algorithm.Trace(val, to, in Grid, BlockedGridThreshold, NeighbourThreshold, UseNeighbourThresholds);
		}
	}
}
