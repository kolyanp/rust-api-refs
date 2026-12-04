using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct DualContourMeshJob : IJob
{
	public int cellCount;

	public Reader cellVertices;

	public Reader quads;

	public NativeList<MarchVertex> vertices;

	public NativeList<int> indices;

	public void Execute()
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		vertices.ResizeUninitialized(cellVertices.Count());
		indices.ResizeUninitialized(quads.Count() * 6);
		NativeArray<MarchVertex> val = vertices.AsArray();
		NativeArray<int> val2 = indices.AsArray();
		NativeArray<int> val3 = new NativeArray<int>(cellCount, (Allocator)2, (NativeArrayOptions)0);
		int num = 0;
		for (int i = 0; i < cellVertices.ForEachCount; i++)
		{
			int num2 = cellVertices.BeginForEachIndex(i);
			int num3 = 0;
			while (num3 < num2)
			{
				DualContourVertex dualContourVertex = cellVertices.Read<DualContourVertex>();
				val3[dualContourVertex.Cell] = num;
				val[num] = dualContourVertex.Vertex;
				num3++;
				num++;
			}
			cellVertices.EndForEachIndex();
		}
		int num4 = 0;
		for (int j = 0; j < quads.ForEachCount; j++)
		{
			int num5 = quads.BeginForEachIndex(j);
			int num6 = 0;
			while (num6 < num5)
			{
				int4 cells = quads.Read<DualContourQuad>().Cells;
				int num7 = val3[cells.x];
				int num8 = val3[cells.y];
				int num9 = val3[cells.z];
				int num10 = val3[cells.w];
				val2[num4] = num7;
				val2[num4 + 1] = num8;
				val2[num4 + 2] = num9;
				val2[num4 + 3] = num7;
				val2[num4 + 4] = num9;
				val2[num4 + 5] = num10;
				num6++;
				num4 += 6;
			}
			quads.EndForEachIndex();
		}
		val3.Dispose();
	}
}
