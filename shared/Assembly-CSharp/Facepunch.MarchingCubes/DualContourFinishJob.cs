using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct DualContourFinishJob : IJob
{
	public DualContourMerge merge;

	public NativeList<MarchVertex> vertices;

	public NativeList<int> indices;

	public void Execute()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		int length = merge.Vertices.Length;
		merge.MergePatches(0, length);
		NativeArray<int> val = new NativeArray<int>(length, (Allocator)2, (NativeArrayOptions)0);
		vertices.Capacity = length;
		for (int i = 0; i < length; i++)
		{
			ref MergeVertex reference = ref merge.Vertices.ElementAt(i);
			if (reference.MergedInto >= 0 && reference.MergedInto != i)
			{
				val[i] = val[reference.MergedInto];
				continue;
			}
			val[i] = vertices.Length;
			if (reference.MergedInto < 0)
			{
				vertices.AddNoResize(new MarchVertex(reference.Position, reference.Normal, reference.Curvature));
				continue;
			}
			ref MergePatch reference2 = ref merge.Patches.ElementAt(i);
			vertices.AddNoResize(new MarchVertex(reference2.Position, reference2.Normal, reference2.Curvature));
		}
		indices.ResizeUninitialized(merge.Quads.Length * 6);
		NativeArray<int> val2 = indices.AsArray();
		int num = 0;
		for (int j = 0; j < merge.Quads.Length; j++)
		{
			int4 corners = merge.Quads[j].Corners;
			int a = val[corners.x];
			int b = val[corners.y];
			int num2 = val[corners.z];
			int c = val[corners.w];
			num = WriteTriangle(val2, num, a, b, num2);
			num = WriteTriangle(val2, num, a, num2, c);
		}
		indices.ResizeUninitialized(num);
	}

	private static int WriteTriangle(NativeArray<int> indices, int at, int a, int b, int c)
	{
		if (a == b || b == c || c == a)
		{
			return at;
		}
		indices[at] = a;
		indices[at + 1] = b;
		indices[at + 2] = c;
		return at + 3;
	}
}
