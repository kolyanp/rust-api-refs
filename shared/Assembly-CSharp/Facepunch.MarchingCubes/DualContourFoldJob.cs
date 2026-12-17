using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct DualContourFoldJob : IJobParallelFor
{
	private struct Corner
	{
		public float3 Position;

		public float3 Facing;

		public int Vertex;

		public int Patch;
	}

	[NativeDisableParallelForRestriction]
	public DualContourMerge merge;

	public byte pass;

	public void Execute(int z)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		for (int i = merge.QuadStart[z]; i < merge.QuadStart[z + 1]; i++)
		{
			int4 corners = merge.Quads[i].Corners;
			Corner a = CornerAt(corners.x);
			Corner b = CornerAt(corners.y);
			Corner b2 = CornerAt(corners.z);
			Corner c = CornerAt(corners.w);
			if (a.Patch >= 0 || b.Patch >= 0 || b2.Patch >= 0 || c.Patch >= 0)
			{
				MarkIfFolded(in a, in b, in b2);
				MarkIfFolded(in a, in b2, in c);
			}
		}
	}

	private Corner CornerAt(int number)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		ref MergeVertex reference = ref merge.Vertices.ElementAt(number);
		if (reference.MergedInto >= 0)
		{
			return new Corner
			{
				Position = reference.Position,
				Facing = reference.Facing,
				Vertex = reference.MergedInto,
				Patch = -1
			};
		}
		ref MergePatch reference2 = ref merge.Patches.ElementAt(reference.PatchOf);
		if (reference2.Rejected || (reference2.FoldedIn != 0 && reference2.FoldedIn != pass))
		{
			return new Corner
			{
				Position = reference.Position,
				Facing = reference.Facing,
				Vertex = number,
				Patch = -1
			};
		}
		return new Corner
		{
			Position = reference2.Position,
			Facing = reference2.Facing,
			Vertex = reference.PatchOf,
			Patch = reference.PatchOf
		};
	}

	private void MarkIfFolded(in Corner a, in Corner b, in Corner c)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		if (a.Vertex != b.Vertex && b.Vertex != c.Vertex && c.Vertex != a.Vertex && !(math.dot(math.cross(b.Position - a.Position, c.Position - a.Position), a.Facing + b.Facing + c.Facing) > 0f))
		{
			if (a.Patch >= 0)
			{
				merge.Patches.ElementAt(a.Patch).FoldedIn = pass;
			}
			if (b.Patch >= 0)
			{
				merge.Patches.ElementAt(b.Patch).FoldedIn = pass;
			}
			if (c.Patch >= 0)
			{
				merge.Patches.ElementAt(c.Patch).FoldedIn = pass;
			}
		}
	}
}
