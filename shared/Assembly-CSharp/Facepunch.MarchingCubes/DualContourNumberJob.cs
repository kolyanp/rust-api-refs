using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct DualContourNumberJob : IJobParallelFor
{
	[NativeDisableParallelForRestriction]
	public DualContourMerge merge;

	public Reader cellVertices;

	public void Execute(int z)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		int3 cells = merge.Cells;
		int num = z * cells.x * cells.y;
		int num2 = merge.VertexStart[z];
		int num3 = cellVertices.BeginForEachIndex(z);
		int num4 = 0;
		while (num4 < num3)
		{
			DualContourVertex dualContourVertex = cellVertices.Read<DualContourVertex>();
			int num5 = dualContourVertex.Cell - num;
			merge.Numbers[dualContourVertex.Cell] = num2;
			merge.Vertices[num2] = new MergeVertex
			{
				Position = dualContourVertex.Vertex.position,
				Facing = math.normalizesafe(dualContourVertex.Vertex.normal, default(float3)),
				Normal = dualContourVertex.Vertex.normal,
				Curvature = dualContourVertex.Vertex.curvature,
				Cube = new int3(num5 % cells.x, num5 / cells.x, z),
				MergedInto = -1,
				PatchOf = num2
			};
			num4++;
			num2++;
		}
		cellVertices.EndForEachIndex();
	}
}
