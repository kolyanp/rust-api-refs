using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

internal struct DualContourMerge(int3 cells, float scale)
{
	public const int Levels = 3;

	public const float Distance = 0.05f;

	public const float CosAngle = 0.99756f;

	public const float CreaseCosAngle = 0.985f;

	public const int FoldPasses = 2;

	public int3 Cells = cells;

	public float Scale = scale;

	[NativeDisableParallelForRestriction]
	public NativeArray<int> VertexStart = new NativeArray<int>(cells.z + 1, (Allocator)3, (NativeArrayOptions)0);

	[NativeDisableParallelForRestriction]
	public NativeArray<int> QuadStart = new NativeArray<int>(cells.z + 1, (Allocator)3, (NativeArrayOptions)0);

	[NativeDisableParallelForRestriction]
	public NativeArray<int> Numbers = new NativeArray<int>(cells.x * cells.y * cells.z, (Allocator)3, (NativeArrayOptions)0);

	[NativeDisableParallelForRestriction]
	public NativeList<MergeVertex> Vertices = new NativeList<MergeVertex>(AllocatorHandle.op_Implicit((Allocator)3));

	[NativeDisableParallelForRestriction]
	public NativeList<MergePatch> Patches = new NativeList<MergePatch>(AllocatorHandle.op_Implicit((Allocator)3));

	[NativeDisableParallelForRestriction]
	public NativeList<MergeQuad> Quads = new NativeList<MergeQuad>(AllocatorHandle.op_Implicit((Allocator)3));

	public void Dispose(JobHandle handle)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		VertexStart.Dispose(handle);
		QuadStart.Dispose(handle);
		Numbers.Dispose(handle);
		Vertices.Dispose(handle);
		Patches.Dispose(handle);
		Quads.Dispose(handle);
	}

	public int FindPatch(int vertex)
	{
		while (true)
		{
			ref MergeVertex reference = ref Vertices.ElementAt(vertex);
			if (reference.PatchOf == vertex)
			{
				break;
			}
			reference.PatchOf = Vertices.ElementAt(reference.PatchOf).PatchOf;
			vertex = reference.PatchOf;
		}
		return vertex;
	}

	public void MergePatches(int start, int end)
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		for (int i = start; i < end; i++)
		{
			ref MergeVertex reference = ref Vertices.ElementAt(i);
			if (reference.MergedInto < 0)
			{
				ref MergePatch reference2 = ref Patches.ElementAt(reference.PatchOf);
				if (!reference2.Rejected && reference2.FoldedIn == 0)
				{
					reference.MergedInto = reference.PatchOf;
					reference.Position = reference2.Position;
					reference.Facing = reference2.Facing;
				}
			}
		}
	}
}
