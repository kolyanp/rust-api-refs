using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct DualContourJoinJob : IJobParallelFor
{
	[NativeDisableParallelForRestriction]
	public DualContourMerge merge;

	public Reader quads;

	public void Execute(int z)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		int num = merge.QuadStart[z];
		int num2 = quads.BeginForEachIndex(z);
		int num3 = 0;
		while (num3 < num2)
		{
			int4 cells = quads.Read<DualContourQuad>().Cells;
			int4 corners = new int4(merge.Numbers[cells.x], merge.Numbers[cells.y], merge.Numbers[cells.z], merge.Numbers[cells.w]);
			int num4 = 0;
			for (int i = 0; i < 4; i++)
			{
				ref MergeVertex reference = ref merge.Vertices.ElementAt(corners[i]);
				ref MergeVertex reference2 = ref merge.Vertices.ElementAt(corners[(i + 1) & 3]);
				float num5 = math.dot(reference.Facing, reference2.Facing);
				if (num5 >= 0.99756f)
				{
					num4 |= 1 << i;
				}
				if (!(num5 >= 0.985f))
				{
					reference.OnCrease = true;
					reference2.OnCrease = true;
				}
			}
			merge.Quads[num] = new MergeQuad
			{
				Corners = corners,
				Joins = num4
			};
			num3++;
			num++;
		}
		quads.EndForEachIndex();
	}
}
