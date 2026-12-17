using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;

namespace Facepunch.MarchingCubes;

[BurstCompile(DisableSafetyChecks = true)]
internal struct DualContourPrepareJob : IJob
{
	public DualContourMerge merge;

	public void Execute()
	{
		merge.VertexStart[0] = 0;
		merge.QuadStart[0] = 0;
		for (int i = 1; i <= merge.Cells.z; i++)
		{
			ref NativeArray<int> vertexStart = ref merge.VertexStart;
			int num = i;
			vertexStart[num] += merge.VertexStart[i - 1];
			vertexStart = ref merge.QuadStart;
			num = i;
			vertexStart[num] += merge.QuadStart[i - 1];
		}
		merge.Vertices.ResizeUninitialized(merge.VertexStart[merge.Cells.z]);
		merge.Patches.ResizeUninitialized(merge.VertexStart[merge.Cells.z]);
		merge.Quads.ResizeUninitialized(merge.QuadStart[merge.Cells.z]);
	}
}
