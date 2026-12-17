using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

public static class DualContouring
{
	private const int CellsPerBatch = 2048;

	public static JobHandle Schedule(QuantizedFloatData3DArray data, float iso, float3 vertexOffset, float scale, bool withCurvature, out NativeList<MarchVertex> vertices, out NativeList<int> indices, JobHandle inputDeps)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_0244: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0253: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		int3 val = data.Bounds - 1;
		int num = math.max(1, 2048 / (val.x * val.y));
		NativeStream val2 = new NativeStream(val.z, AllocatorHandle.op_Implicit((Allocator)3));
		NativeStream val3 = new NativeStream(val.z, AllocatorHandle.op_Implicit((Allocator)3));
		DualContourMerge merge = new DualContourMerge(val, scale);
		vertices = new NativeList<MarchVertex>(AllocatorHandle.op_Implicit((Allocator)3));
		indices = new NativeList<int>(AllocatorHandle.op_Implicit((Allocator)3));
		JobHandle val4 = IJobParallelForExtensions.Schedule<DualContourCellJob>(new DualContourCellJob
		{
			sampler = data,
			cells = val,
			iso = iso,
			vertexOffset = vertexOffset,
			scale = scale,
			withCurvature = withCurvature,
			cellVertices = val2.AsWriter(),
			quads = val3.AsWriter(),
			vertexStart = merge.VertexStart,
			quadStart = merge.QuadStart
		}, val.z, num, inputDeps);
		val4 = IJobExtensions.Schedule<DualContourPrepareJob>(new DualContourPrepareJob
		{
			merge = merge
		}, val4);
		val4 = IJobParallelForExtensions.Schedule<DualContourNumberJob>(new DualContourNumberJob
		{
			merge = merge,
			cellVertices = val2.AsReader()
		}, val.z, num, val4);
		val4 = IJobParallelForExtensions.Schedule<DualContourJoinJob>(new DualContourJoinJob
		{
			merge = merge,
			quads = val3.AsReader()
		}, val.z, num, val4);
		int num2 = (val.z - 1 >> 3) + 1;
		for (int num3 = 3; num3 >= 1; num3--)
		{
			val4 = IJobParallelForExtensions.Schedule<DualContourGroupJob>(new DualContourGroupJob
			{
				merge = merge,
				level = num3
			}, num2, 1, val4);
			for (int i = 1; i <= 2; i++)
			{
				val4 = IJobParallelForExtensions.Schedule<DualContourFoldJob>(new DualContourFoldJob
				{
					merge = merge,
					pass = (byte)i
				}, val.z, num, val4);
			}
		}
		val4 = IJobExtensions.Schedule<DualContourFinishJob>(new DualContourFinishJob
		{
			merge = merge,
			vertices = vertices,
			indices = indices
		}, val4);
		val2.Dispose(val4);
		val3.Dispose(val4);
		merge.Dispose(val4);
		return val4;
	}
}
