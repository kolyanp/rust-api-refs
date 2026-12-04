using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

public static class DualContouring
{
	private const int CellsPerBatch = 16384;

	public static JobHandle Schedule(QuantizedFloatData3DArray data, float iso, float3 vertexOffset, float scale, bool withCurvature, out NativeList<MarchVertex> vertices, out NativeList<int> indices, JobHandle inputDeps)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		int3 val = data.Bounds - 1;
		int num = val.x * val.y;
		NativeStream val2 = new NativeStream(val.z, AllocatorHandle.op_Implicit((Allocator)3));
		NativeStream val3 = new NativeStream(val.z, AllocatorHandle.op_Implicit((Allocator)3));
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
			quads = val3.AsWriter()
		}, val.z, math.max(1, 16384 / num), inputDeps);
		val4 = IJobExtensions.Schedule<DualContourMeshJob>(new DualContourMeshJob
		{
			cellCount = num * val.z,
			cellVertices = val2.AsReader(),
			quads = val3.AsReader(),
			vertices = vertices,
			indices = indices
		}, val4);
		val2.Dispose(val4);
		val3.Dispose(val4);
		return val4;
	}
}
