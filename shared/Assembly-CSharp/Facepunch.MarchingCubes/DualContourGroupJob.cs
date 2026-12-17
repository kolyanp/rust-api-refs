using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct DualContourGroupJob : IJobParallelFor
{
	[NativeDisableParallelForRestriction]
	public DualContourMerge merge;

	public int level;

	public void Execute(int slab)
	{
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		int num = slab << 3;
		int num2 = math.min(num + 8, merge.Cells.z);
		int num3 = merge.VertexStart[num];
		int num4 = merge.VertexStart[num2];
		if (level < 3)
		{
			merge.MergePatches(num3, num4);
		}
		for (int i = num3; i < num4; i++)
		{
			ref MergeVertex reference = ref merge.Vertices.ElementAt(i);
			if (reference.MergedInto < 0)
			{
				reference.PatchOf = i;
			}
		}
		JoinPatches(slab, num, num2);
		for (int j = num3; j < num4; j++)
		{
			ref MergeVertex reference2 = ref merge.Vertices.ElementAt(j);
			if (reference2.MergedInto < 0)
			{
				int num5 = (reference2.PatchOf = merge.FindPatch(j));
				ref MergePatch reference3 = ref merge.Patches.ElementAt(num5);
				if (num5 == j)
				{
					reference3 = default;
				}
				ref float3 position = ref reference3.Position;
				position += reference2.Position;
				ref float3 normal = ref reference3.Normal;
				normal += reference2.Facing;
				reference3.Curvature += reference2.Curvature;
				reference3.Count++;
			}
		}
		for (int k = num3; k < num4; k++)
		{
			ref MergeVertex reference4 = ref merge.Vertices.ElementAt(k);
			if (reference4.MergedInto < 0 && reference4.PatchOf == k)
			{
				ref MergePatch reference5 = ref merge.Patches.ElementAt(k);
				ref float3 position2 = ref reference5.Position;
				position2 /= (float)reference5.Count;
				reference5.Facing = math.normalizesafe(reference5.Normal, default(float3));
				reference5.Curvature /= reference5.Count;
				reference5.Rejected = reference5.Count < 2;
			}
		}
		RejectBentPatches(num3, num4);
	}

	private void JoinPatches(int slab, int firstSlice, int endSlice)
	{
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		int num = merge.QuadStart[firstSlice];
		int num2 = merge.QuadStart[math.min(endSlice + 1, merge.Cells.z)];
		for (int i = num; i < num2; i++)
		{
			MergeQuad mergeQuad = merge.Quads[i];
			if (mergeQuad.Joins == 0)
			{
				continue;
			}
			for (int j = 0; j < 4; j++)
			{
				if ((mergeQuad.Joins & (1 << j)) == 0)
				{
					continue;
				}
				int num3 = mergeQuad.Corners[j];
				int num4 = mergeQuad.Corners[(j + 1) & 3];
				ref MergeVertex reference = ref merge.Vertices.ElementAt(num3);
				ref MergeVertex reference2 = ref merge.Vertices.ElementAt(num4);
				if (reference.Cube.z >> 3 == slab && !math.any(reference.Cube >> level != reference2.Cube >> level) && reference.OnCrease == reference2.OnCrease && reference.MergedInto < 0 && reference2.MergedInto < 0)
				{
					int num5 = merge.FindPatch(num3);
					int num6 = merge.FindPatch(num4);
					if (num5 != num6)
					{
						merge.Vertices.ElementAt(math.max(num5, num6)).PatchOf = math.min(num5, num6);
					}
				}
			}
		}
	}

	private void RejectBentPatches(int start, int end)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		float num = 0.05f * merge.Scale;
		for (int i = start; i < end; i++)
		{
			ref MergeVertex reference = ref merge.Vertices.ElementAt(i);
			if (reference.MergedInto < 0)
			{
				ref MergePatch reference2 = ref merge.Patches.ElementAt(reference.PatchOf);
				if (!reference2.Rejected)
				{
					bool flag = math.dot(reference.Facing, reference2.Facing) < 0.99756f;
					bool flag2 = math.abs(math.dot(reference.Position - reference2.Position, reference2.Facing)) > num;
					reference2.Rejected = flag | flag2;
				}
			}
		}
	}
}
