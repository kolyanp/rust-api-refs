using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UtilityJobs;

namespace Facepunch.MarchingCubes;

public class SDFSet : FacepunchBehaviour, IDisposable
{
	private enum StrokeKind : byte
	{
		None,
		Shape,
		Grab
	}

	public GameObject TargetRoot;

	public GameObjectRef ChunkPrefab;

	public float ChunkScale;

	public float iso;

	[Tooltip("What the march shows in place of the carve when censorsigns is on")]
	public SDFCensorMode CensorMode;

	[NonSerialized]
	public NativeArray<byte> Protection;

	[NonSerialized]
	public NativeArray<byte> Extent;

	[NonSerialized]
	public int3 FloodFillSeed;

	[NonSerialized]
	private NativeList<Shape> Modifications;

	[NonSerialized]
	public List<SDFChunk> Chunks;

	[NonSerialized]
	public List<SDFChunk> CensorChunks;

	private StrokeKind stroke;

	private bool strokeIsAdditive;

	private float strokeSmoothing;

	private float3 grabCentre;

	private float grabRadius;

	private FixedList128Bytes<GrabHandle> grabHandles;

	private const float GrabStepFraction = 0.5f;

	public const float SoftnessFraction = 0.15f;

	[NonSerialized]
	public bool3 MirrorAxes;

	public bool HasCarveLimits => Protection.IsCreated;

	public JobHandle DataDependency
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

	public bool IsCreated { get; private set; }

	public bool IsStroking => stroke != StrokeKind.None;

	public float3 MirrorCentre
	{
		get
		{
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			return float3.op_Implicit(Chunks[0].ChunkBoundsSetSpace.center) - 0.5f;
		}
	}

	public bool IsPreviewing { get; private set; }

	public float3 GrabCentre
	{
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return grabCentre;
		}
	}

	public float3 GrabOffset
	{
		get
		{
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			if (grabHandles.Length <= 0)
			{
				return float3.zero;
			}
			return grabHandles[0].Offset;
		}
	}

	public void SetCarveLimits(byte[] protection, byte[] extent, int3 seed)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		AssignCarveLimits(new NativeArray<byte>(protection, (Allocator)4), new NativeArray<byte>(extent, (Allocator)4), seed);
	}

	public void SetCarveLimits(NativeArray<byte> protection, NativeArray<byte> extent, int3 seed)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (!protection.IsCreated || !extent.IsCreated)
		{
			AssignCarveLimits(default, default, seed);
		}
		else
		{
			AssignCarveLimits(new NativeArray<byte>(protection, (Allocator)4), new NativeArray<byte>(extent, (Allocator)4), seed);
		}
	}

	private void AssignCarveLimits(NativeArray<byte> protection, NativeArray<byte> extent, int3 seed)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		CompleteDataJobs();
		NativeArrayEx.SafeDispose(ref Protection);
		NativeArrayEx.SafeDispose(ref Extent);
		Protection = protection;
		Extent = extent;
		FloodFillSeed = seed;
	}

	public JobHandle ConsumeDataDependency()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		JobHandle dataDependency = DataDependency;
		DataDependency = default;
		return dataDependency;
	}

	public void AddDataDependency(JobHandle handle)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		DataDependency = JobHandle.CombineDependencies(DataDependency, handle);
	}

	public void CompleteDataJobs()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		JobHandle val = DataDependency;
		val.Complete();
		val = (DataDependency = default);
	}

	public void Init()
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		Modifications = new NativeList<Shape>(AllocatorHandle.op_Implicit((Allocator)4));
		Chunks = new List<SDFChunk>();
		stroke = StrokeKind.None;
		IsPreviewing = false;
		iso = 128f;
		IsCreated = true;
	}

	public SDFChunk AddChunk(int3 origin, int3 bounds)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		SDFChunk component = ChunkPrefab.Instantiate(TargetRoot.transform).GetComponent<SDFChunk>();
		component.Init(this, Chunks.Count, origin, bounds, ChunkScale, iso);
		Chunks.Add(component);
		return component;
	}

	public SDFChunk AddCensorChunk(SDFChunk copyOf)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		SDFChunk component = ChunkPrefab.Instantiate(TargetRoot.transform).GetComponent<SDFChunk>();
		component.Init(this, copyOf.ChunkId, copyOf.Origin, copyOf.DataArray.Bounds, ChunkScale, iso);
		CensorChunks.Add(component);
		return component;
	}

	public void ClearAllMods()
	{
		CompleteDataJobs();
		Modifications.Clear();
	}

	public void ScheduleClearAllMods()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		ClearListJob<Shape> clearListJob = new ClearListJob<Shape>
		{
			List = Modifications
		};
		DataDependency = IJobExtensions.Schedule<ClearListJob<Shape>>(clearListJob, DataDependency);
	}

	public void ClearChunks()
	{
		CompleteDataJobs();
		foreach (SDFChunk chunk in Chunks)
		{
			chunk.FillEmpty();
		}
	}

	public static float SmoothingForRadius(float softness, float radius)
	{
		return math.min(softness * 0.15f * radius, 1.25f);
	}

	public void AddMod(in Shape shape)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		CompleteDataJobs();
		int length = Modifications.Length;
		Modifications.Add(ref shape);
		float3 mirrorCentre = MirrorCentre;
		for (int i = 0; i < 3; i++)
		{
			if (MirrorAxes[i])
			{
				int length2 = Modifications.Length;
				for (int j = length; j < length2; j++)
				{
					ref NativeList<Shape> modifications = ref Modifications;
					Shape shape2 = Modifications[j].Mirrored(i, mirrorCentre[i]);
					modifications.Add(ref shape2);
				}
			}
		}
	}

	public void AddSphereMod(float3 blockSpacePos, float radius, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.Sphere, blockSpacePos, new float3(radius), quaternion.identity, isAdditive, smoothing));
	}

	public void AddSmoothMod(float3 blockSpacePos, float radius, float strength)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.Smooth, blockSpacePos, new float3(radius, strength, 0f), quaternion.identity, isAdditive: false, 0f));
	}

	public void AddAABBMod(float3 blockSpacePos, float3 extents, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.AABB, blockSpacePos, extents, quaternion.identity, isAdditive, smoothing));
	}

	public void AddOBBMod(float3 blockSpacePos, float3 extents, quaternion rotation, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.OBB, blockSpacePos, extents, rotation, isAdditive, smoothing));
	}

	public void AddSharpOBBMod(float3 blockSpacePos, float3 extents, quaternion rotation, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.SharpOBB, blockSpacePos, extents, rotation, isAdditive, smoothing));
	}

	public void AddCylinderMod(float3 blockSpacePos, float3 extents, quaternion rotation, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.Cylinder, blockSpacePos, extents, rotation, isAdditive, smoothing));
	}

	public void AddCapsuleMod(float3 blockSpacePos, float3 extents, quaternion rotation, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.Capsule, blockSpacePos, extents, rotation, isAdditive, smoothing));
	}

	public void AddConeMod(float3 blockSpacePos, float3 extents, quaternion rotation, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.Cone, blockSpacePos, extents, rotation, isAdditive, smoothing));
	}

	public void AddHexPrismMod(float3 blockSpacePos, float3 extents, quaternion rotation, bool isAdditive, float smoothing = 0f)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		AddMod(new Shape(ShapeType.HexPrism, blockSpacePos, extents, rotation, isAdditive, smoothing));
	}

	public void ScheduleRedistanceAllChunks()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		JobHandle val = DataDependency;
		foreach (SDFChunk chunk in Chunks)
		{
			val = JobHandle.CombineDependencies(val, chunk.ScheduleRedistance(DataDependency));
		}
		DataDependency = val;
	}

	public void BeginShapeStroke(bool isAdditive, float smoothing)
	{
		BeginStroke(StrokeKind.Shape);
		strokeIsAdditive = isAdditive;
		strokeSmoothing = smoothing;
	}

	public void BeginShapePreview(bool isAdditive, float smoothing)
	{
		if (IsPreviewing)
		{
			foreach (SDFChunk chunk in Chunks)
			{
				chunk.RestartStroke();
			}
			stroke = StrokeKind.Shape;
		}
		else
		{
			BeginStroke(StrokeKind.Shape);
			IsPreviewing = true;
		}
		strokeIsAdditive = isAdditive;
		strokeSmoothing = smoothing;
	}

	public void EndPreview()
	{
		if (!IsPreviewing)
		{
			return;
		}
		IsPreviewing = false;
		stroke = StrokeKind.None;
		ClearAllMods();
		foreach (SDFChunk chunk in Chunks)
		{
			chunk.RevertStroke();
		}
	}

	public void BeginGrab(float3 blockSpacePos, float radius)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		BeginStroke(StrokeKind.Grab);
		grabCentre = blockSpacePos;
		grabRadius = radius;
		SetGrabHandles(float3.zero);
		foreach (SDFChunk chunk in Chunks)
		{
			chunk.InitGrabPayload(in grabHandles, radius);
		}
	}

	public void SetGrabOffset(float3 offset)
	{
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		float num = grabRadius * 0.5f;
		while (math.lengthsq(offset) > num * num)
		{
			float3 val = math.normalize(offset) * num;
			SetGrabHandles(val);
			RegenerateAllChunks();
			foreach (SDFChunk chunk in Chunks)
			{
				chunk.RebaseGrab();
			}
			grabCentre += val;
			offset -= val;
		}
		SetGrabHandles(offset);
	}

	private void SetGrabHandles(float3 offset)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		grabHandles.Clear();
		ref FixedList128Bytes<GrabHandle> reference = ref grabHandles;
		GrabHandle grabHandle = new GrabHandle
		{
			Centre = grabCentre,
			Offset = offset
		};
		reference.Add(ref grabHandle);
		float3 mirrorCentre = MirrorCentre;
		for (int i = 0; i < 3; i++)
		{
			if (MirrorAxes[i])
			{
				int length = grabHandles.Length;
				for (int j = 0; j < length; j++)
				{
					GrabHandle grabHandle2 = grabHandles[j];
					grabHandle2.Centre[i] = 2f * mirrorCentre[i] - grabHandle2.Centre[i];
					grabHandle2.Offset[i] = 0f - grabHandle2.Offset[i];
					grabHandles.Add(ref grabHandle2);
				}
			}
		}
	}

	private void BeginStroke(StrokeKind kind)
	{
		CompleteDataJobs();
		foreach (SDFChunk chunk in Chunks)
		{
			chunk.BeginStroke();
		}
		stroke = kind;
	}

	public void EndStroke()
	{
		stroke = StrokeKind.None;
	}

	public void RegenerateAllChunks()
	{
		ScheduleRegenerateAllChunks();
		CompleteDataJobs();
	}

	public void ScheduleRegenerateAllChunks()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		if (Chunks.Count != 0)
		{
			CompleteDataJobs();
			JobHandle val = DataDependency;
			ReadOnly<Shape> mods = Modifications.AsReadOnly();
			for (int i = 0; i < Chunks.Count; i++)
			{
				val = JobHandle.CombineDependencies(val, stroke switch
				{
					StrokeKind.Shape => Chunks[i].GenerateShapeStrokeChunkData(mods, strokeIsAdditive, strokeSmoothing, DataDependency), 
					StrokeKind.Grab => Chunks[i].GenerateGrabChunkData(in grabHandles, grabRadius, DataDependency), 
					_ => Chunks[i].GenerateChunkData(mods, DataDependency), 
				});
			}
			DataDependency = val;
		}
	}

	public int GetMaxYLayer()
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		CompleteDataJobs();
		NativeReference<int> maxYLayer = new NativeReference<int>(AllocatorHandle.op_Implicit((Allocator)3), (NativeArrayOptions)1);
		FindMaxYLayerJob findMaxYLayerJob = new FindMaxYLayerJob
		{
			data = Chunks[0].DataArray,
			iso = iso,
			maxYLayer = maxYLayer
		};
		IJobExtensions.RunByRef<FindMaxYLayerJob>(ref findMaxYLayerJob);
		int value = maxYLayer.Value;
		maxYLayer.Dispose(default(JobHandle));
		return value;
	}

	public void OnDestroy()
	{
		Dispose();
	}

	public void Dispose()
	{
		IsCreated = false;
		CompleteDataJobs();
		NativeListEx.SafeDispose(ref Modifications);
		NativeArrayEx.SafeDispose(ref Protection);
		NativeArrayEx.SafeDispose(ref Extent);
		if (Chunks != null)
		{
			foreach (SDFChunk chunk in Chunks)
			{
				if (Object.op_Implicit((Object)(object)chunk))
				{
					chunk.Dispose();
				}
			}
		}
		if (CensorChunks == null)
		{
			return;
		}
		foreach (SDFChunk censorChunk in CensorChunks)
		{
			if (Object.op_Implicit((Object)(object)censorChunk))
			{
				censorChunk.Dispose();
			}
		}
	}
}
