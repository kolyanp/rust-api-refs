using System;
using System.Runtime.CompilerServices;
using Facepunch.NativeMeshSimplification;
using Unity.Collections;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Facepunch.MarchingCubes;

public class MarchingCubesGenerator : IDisposable
{
	public const int MaxMipLevel = 2;

	private readonly NativeMeshSimplifier _simplifier;

	private readonly QuantizedFloatData3DArray[] mips = new QuantizedFloatData3DArray[2];

	private int3 mipSourceBounds;

	public Mesh Mesh { get; set; }

	public Mesh MeshForCollision { get; set; }

	public MeshCollider MeshCollider { get; set; }

	public float3 Offset
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public float Scale { get; set; }

	public TimeSince SinceLastUse
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public bool UsedSinceLastFree { get; set; }

	public EntityId MeshInstanceId
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return ((Object)Mesh).GetEntityId();
		}
	}

	public EntityId CollisionMeshInstanceId
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return ((Object)MeshForCollision).GetEntityId();
		}
	}

	public Bounds MeshSpaceBounds
	{
		[CompilerGenerated]
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return field;
		}
		[CompilerGenerated]
		private set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			field = value;
		}
	}

	public static int ClampRenderMeshCount(int count)
	{
		return math.clamp(count, 0, 3);
	}

	public MarchingCubesGenerator(Mesh meshToUpdate, Mesh meshForCollision, MeshCollider meshCollider, float3 vertexOffset, float vertexScale)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		Mesh = meshToUpdate;
		MeshForCollision = meshForCollision;
		MeshCollider = meshCollider;
		_simplifier = new NativeMeshSimplifier();
		Offset = vertexOffset;
		Scale = vertexScale;
	}

	public int TotalNativeMemoryUsage()
	{
		int num = 0;
		for (int i = 0; i < mips.Length; i++)
		{
			if (mips[i].IsCreated)
			{
				num += mips[i].NumCells;
			}
		}
		return num;
	}

	public void ZeroOutAllocations()
	{
		UsedSinceLastFree = false;
		DisposeMips();
	}

	private void DisposeMips()
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < mips.Length; i++)
		{
			mips[i].Dispose();
			mips[i] = default;
		}
		mipSourceBounds = default;
	}

	private void MarkUsed()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		SinceLastUse = TimeSince.op_Implicit(0f);
		UsedSinceLastFree = true;
	}

	public JobHandle ScheduleMarchChain(SDFSet set, int renderMeshCount, int colliderMipLevel, bool censored, bool withCurvature, NativeList<MeshDataArray> results, JobHandle inputDeps)
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		Debug.Assert(set.Chunks.Count == 1);
		colliderMipLevel = math.clamp(colliderMipLevel, 0, 2);
		renderMeshCount = ClampRenderMeshCount(renderMeshCount);
		censored &= set.CensorChunks != null && set.CensorChunks.Count > 0;
		QuantizedFloatData3DArray dataArray = set.Chunks[0].DataArray;
		QuantizedFloatData3DArray source = (censored ? set.CensorChunks[0].DataArray : dataArray);
		JobHandle val = inputDeps;
		int length = results.Length;
		MeshDataArray val2 = default;
		results.Add(ref val2);
		bool flag = (Object)(object)MeshForCollision != (Object)null;
		bool flag2 = flag && !censored && colliderMipLevel < renderMeshCount;
		if (flag && !flag2)
		{
			val = ScheduleMipPyramid(dataArray, set.iso, colliderMipLevel, val);
			val = ScheduleLevelMarch(dataArray, set.iso, colliderMipLevel, out var vertices, out var indices, withNormals: false, val);
			val = ScheduleMeshWrite(vertices, indices, out var meshData, withNormals: false, val);
			results[length] = meshData;
			vertices.Dispose(val);
			indices.Dispose(val);
		}
		if (renderMeshCount == 0)
		{
			set.AddDataDependency(val);
			return val;
		}
		val = ScheduleMipPyramid(source, set.iso, renderMeshCount - 1, val);
		JobHandle val3 = default;
		for (int i = 0; i < renderMeshCount; i++)
		{
			JobHandle inputDeps2 = ScheduleLevelMarch(source, set.iso, i, out var vertices2, out var indices2, withNormals: true, val, withCurvature);
			JobHandle val4 = ScheduleMeshWrite(vertices2, indices2, out var meshData2, withNormals: true, inputDeps2, withCurvature);
			results.Add(ref meshData2);
			if (flag2 && i == colliderMipLevel)
			{
				JobHandle val5 = ScheduleMeshWrite(vertices2, indices2, out var meshData3, withNormals: false, inputDeps2);
				results[length] = meshData3;
				val4 = JobHandle.CombineDependencies(val4, val5);
			}
			vertices2.Dispose(val4);
			indices2.Dispose(val4);
			val3 = JobHandle.CombineDependencies(val3, val4);
		}
		set.AddDataDependency(val3);
		return val3;
	}

	private JobHandle ScheduleLevelMarch(QuantizedFloatData3DArray source, float iso, int level, out NativeList<MarchVertex> vertices, out NativeList<int> indices, bool withNormals, JobHandle inputDeps, bool withCurvature = false)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		QuantizedFloatData3DArray data3DArray = ((level == 0) ? source : mips[level - 1]);
		return ScheduleSDFMarch(data3DArray, iso, level, source.Bounds, out vertices, out indices, inputDeps, withNormals, withCurvature);
	}

	public JobHandle ScheduleSDFMarch(SDFSet set, bool isCensored, int mipLevel, out NativeList<MarchVertex> vertices, out NativeList<int> indices, JobHandle inputDeps, bool withNormals = true, bool withCurvature = false)
	{
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		Debug.Assert(set.Chunks.Count == 1);
		QuantizedFloatData3DArray source = (isCensored ? set.CensorChunks[0].DataArray : set.Chunks[0].DataArray);
		mipLevel = math.clamp(mipLevel, 0, 2);
		if (mipLevel > 0)
		{
			inputDeps = ScheduleMipPyramid(source, set.iso, mipLevel, inputDeps);
		}
		return ScheduleLevelMarch(source, set.iso, mipLevel, out vertices, out indices, withNormals, inputDeps, withCurvature);
	}

	private JobHandle ScheduleMipPyramid(QuantizedFloatData3DArray source, float iso, int mipLevel, JobHandle inputDeps)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		if (!math.all(mipSourceBounds == source.Bounds))
		{
			DisposeMips();
			mipSourceBounds = source.Bounds;
		}
		JobHandle val = inputDeps;
		for (int i = 1; i <= mipLevel; i++)
		{
			QuantizedFloatData3DArray quantizedFloatData3DArray = mips[i - 1];
			if (!quantizedFloatData3DArray.IsCreated)
			{
				quantizedFloatData3DArray.Init(source.Origin, QuantizedFloatData3DArray.MipBounds(source.Bounds, i), (Allocator)4);
				mips[i - 1] = quantizedFloatData3DArray;
			}
			QuantizedFloatData3DArray src = ((i == 1) ? source : mips[i - 2]);
			int numCells = quantizedFloatData3DArray.NumCells;
			int num = math.max(1, numCells / JobsUtility.JobWorkerCount);
			val = IJobParallelForBatchExtensions.Schedule<DownsampleJob>(new DownsampleJob
			{
				src = src,
				dst = quantizedFloatData3DArray
			}, numCells, num, val);
			val = SDFChunk.ScheduleClearBoundaries(quantizedFloatData3DArray, iso, val);
		}
		return val;
	}

	public JobHandle ScheduleSDFMarch(QuantizedFloatData3DArray data3DArray, float iso, out NativeList<MarchVertex> vertices, out NativeList<int> indices, JobHandle inputDeps, bool withNormals = true, bool withCurvature = false)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		return ScheduleSDFMarch(data3DArray, iso, 0, data3DArray.Bounds, out vertices, out indices, inputDeps, withNormals, withCurvature);
	}

	public JobHandle ScheduleSDFMarch(QuantizedFloatData3DArray data3DArray, float iso, int mipLevel, int3 baseBounds, out NativeList<MarchVertex> vertices, out NativeList<int> indices, JobHandle inputDeps, bool withNormals = true, bool withCurvature = false)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		MarkUsed();
		float3 val = new float3(float3.op_Implicit(baseBounds) * 0.5f) + Offset;
		float3 val2 = -val * Scale;
		float3 val3 = (float3.op_Implicit(baseBounds - 1) - val) * Scale;
		MeshSpaceBounds = new Bounds(float3.op_Implicit((val2 + val3) * 0.5f), float3.op_Implicit(val3 - val2));
		int num = 1 << mipLevel;
		float scale = Scale * (float)num;
		float3 vertexOffset = (val - (float)(num - 1) * 0.5f) / (float)num;
		return DualContouring.Schedule(data3DArray, iso, vertexOffset, scale, withNormals & withCurvature, out vertices, out indices, inputDeps);
	}

	public JobHandle ScheduleSimplification(NativeList<float3> verticesIn, NativeList<int> indicesIn, out NativeList<float3> verticesOut, out NativeList<int> indicesOut, JobHandle inputDeps)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		verticesOut = new NativeList<float3>(AllocatorHandle.op_Implicit((Allocator)3));
		indicesOut = new NativeList<int>(AllocatorHandle.op_Implicit((Allocator)3));
		return _simplifier.ScheduleMeshSimplify(0.4f, verticesIn, indicesIn, verticesOut, indicesOut, inputDeps);
	}

	public JobHandle ScheduleMeshWrite(NativeList<MarchVertex> vertices, NativeList<int> indices, out MeshDataArray meshData, bool withNormals, JobHandle inputDeps, bool withCurvature = false)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		meshData = Mesh.AllocateWritableMeshData(1);
		return IJobExtensions.Schedule<WriteMeshDataJob>(new WriteMeshDataJob
		{
			vertices = vertices.AsDeferredJobArray(),
			indices = indices.AsDeferredJobArray(),
			meshData = meshData[0],
			withNormals = withNormals,
			withCurvature = (withNormals & withCurvature)
		}, inputDeps);
	}

	public void ApplyMeshData(MeshDataArray meshData, Mesh toMesh)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("MarchingCubes.ApplyMeshData"))
		{
			if ((Object)(object)toMesh == (Object)null)
			{
				meshData.Dispose();
				return;
			}
			Mesh.ApplyAndDisposeWritableMeshData(meshData, toMesh, (MeshUpdateFlags)9);
			toMesh.bounds = MeshSpaceBounds;
			if (BaseSculpture.LogMeshStats)
			{
				Debug.Log((object)$"{((Object)toMesh).name} : tris({toMesh.GetIndexCount(0) / 3}) verts({toMesh.vertexCount})");
			}
		}
	}

	public void Dispose()
	{
		DisposeMips();
		_simplifier.Dispose();
	}
}
