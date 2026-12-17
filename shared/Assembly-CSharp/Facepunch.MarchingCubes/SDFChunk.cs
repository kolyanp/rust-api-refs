using System;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;

namespace Facepunch.MarchingCubes;

public class SDFChunk : FacepunchBehaviour, IDisposable
{
	[NonSerialized]
	public SDFSet Owner;

	[NonSerialized]
	public int ChunkId;

	[NonSerialized]
	public QuantizedFloatData3DArray DataArray;

	[NonSerialized]
	public int3 Origin;

	[NonSerialized]
	public Bounds ChunkBoundsSetSpace;

	private float _iso;

	private QuantizedFloatData3DArray strokeBase;

	private QuantizedFloatData3DArray strokeField;

	private QuantizedFloatData3DArray grabMovedPayload;

	private QuantizedFloatData3DArray grabMoved;

	public void Init(SDFSet owner, int chunkId, int3 origin, int3 bounds, float scale, float iso)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		Owner = owner;
		ChunkId = chunkId;
		DataArray.Init(origin, bounds, (Allocator)4);
		Origin = origin;
		((Component)this).transform.localPosition = float3.op_Implicit(float3.op_Implicit(Origin) * scale);
		ChunkBoundsSetSpace = new Bounds(float3.op_Implicit(float3.op_Implicit(origin) + float3.op_Implicit(bounds) / 2f), float3.op_Implicit(float3.op_Implicit(bounds)));
		_iso = iso;
	}

	public unsafe void FillEmpty()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		UnsafeUtility.MemSet(NativeArrayUnsafeUtility.GetUnsafePtr<byte>(DataArray.FlatArray), byte.MaxValue, (long)DataArray.FlatArray.Length);
	}

	public QuantizedFloatData3DArray AcquireDataArray()
	{
		Owner.CompleteDataJobs();
		return DataArray;
	}

	public void CopyFrom(SDFChunk source)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		source.Owner.CompleteDataJobs();
		DataArray.FlatArray.CopyFrom(source.DataArray.FlatArray);
	}

	public void CopyToByteArray(ref byte[] arr)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		NativeArray<byte> flatArray = DataArray.FlatArray;
		if (arr.Length < flatArray.Length)
		{
			arr = new byte[flatArray.Length];
		}
		flatArray.CopyTo(arr);
	}

	public unsafe void CopyFromByteArray(ArraySegment<byte> arr)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		NativeArray<byte> flatArray = DataArray.FlatArray;
		if (arr.Count != flatArray.Length)
		{
			Debug.LogError((object)"Trying to load non-matching sized grid");
			return;
		}
		fixed (byte* array = arr.Array)
		{
			void* unsafePtr = NativeArrayUnsafeUtility.GetUnsafePtr<byte>(flatArray);
			int num = UnsafeUtility.SizeOf<byte>();
			UnsafeUtility.MemCpy(unsafePtr, (void*)(array + arr.Offset * num), (long)(arr.Count * num));
		}
		if (Owner.HasCarveLimits)
		{
			SDFChunkJobs.ClampToCarveLimitsJob clampToCarveLimitsJob = new SDFChunkJobs.ClampToCarveLimitsJob
			{
				DataArray = DataArray,
				Protection = Owner.Protection.AsReadOnly(),
				Extent = Owner.Extent.AsReadOnly()
			};
			IJobExtensions.RunByRef<SDFChunkJobs.ClampToCarveLimitsJob>(ref clampToCarveLimitsJob);
			QuantizedFloatData3DArray dataArray = DataArray;
			float iso = _iso;
			JobHandle inputDeps = default;
			inputDeps = ScheduleClearBoundaries(dataArray, iso, inputDeps);
			inputDeps.Complete();
		}
	}

	public JobHandle GenerateCensoredChunk(QuantizedFloatData3DArray srcData, int3 segments, JobHandle inputDeps)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		Debug.Assert(math.all(segments > 0));
		int num = segments.x * segments.y * segments.z;
		int num2 = math.max(1, num / JobsUtility.JobWorkerCount);
		int num3 = (num + num2 - 1) / num2;
		NativeStream val = new NativeStream(num3, AllocatorHandle.op_Implicit((Allocator)3));
		JobHandle val2 = IJobParallelForBatchExtensions.Schedule<SDFChunkJobs.AccumulateCensorBoundsJob>(new SDFChunkJobs.AccumulateCensorBoundsJob
		{
			SrcData = srcData,
			ShapeStream = val.AsWriter(),
			SegmentsX = segments.x,
			SegmentsY = segments.y,
			SegmentsZ = segments.z,
			iso = _iso,
			batchSize = num2
		}, num, num2, inputDeps);
		SDFChunkJobs.ApplyCensorBoundsJob applyCensorBoundsJob = new SDFChunkJobs.ApplyCensorBoundsJob
		{
			OutputArray = DataArray,
			ShapeStream = val.AsReader()
		};
		int num4 = math.max(1, DataArray.Depth / JobsUtility.JobWorkerCount);
		val2 = IJobParallelForExtensions.Schedule<SDFChunkJobs.ApplyCensorBoundsJob>(applyCensorBoundsJob, DataArray.Depth, num4, val2);
		val.Dispose(val2);
		return ScheduleClearBoundaries(DataArray, _iso, val2);
	}

	public static JobHandle ScheduleClearBoundaries(QuantizedFloatData3DArray dataArray, float iso, JobHandle inputDeps)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		SDFChunkJobs.ClearBoundariesJob clearBoundariesJob = new SDFChunkJobs.ClearBoundariesJob
		{
			DataArray = dataArray,
			Iso = iso
		};
		return IJobExtensions.ScheduleByRef<SDFChunkJobs.ClearBoundariesJob>(ref clearBoundariesJob, inputDeps);
	}

	public JobHandle GenerateChunkData(ReadOnly<Shape> mods, JobHandle inputDeps)
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		int start = 0;
		for (int i = 0; i < mods.Length; i++)
		{
			if (mods[i].Type == ShapeType.Smooth)
			{
				inputDeps = ScheduleShapeRun(mods, start, i, DataArray, asStrokeStamp: false, inputDeps);
				SDFChunkJobs.SmoothJob smoothJob = new SDFChunkJobs.SmoothJob
				{
					Origin = float3.op_Implicit(Origin),
					ChunkBounds = ChunkBoundsSetSpace,
					Mod = mods[i],
					DataArray = DataArray
				};
				inputDeps = IJobExtensions.ScheduleByRef<SDFChunkJobs.SmoothJob>(ref smoothJob, inputDeps);
				start = i + 1;
			}
		}
		inputDeps = ScheduleShapeRun(mods, start, mods.Length, DataArray, asStrokeStamp: false, inputDeps);
		return ScheduleCleanup(inputDeps);
	}

	public unsafe void BeginStroke()
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		if (!strokeBase.IsCreated)
		{
			strokeBase.Init(Origin, DataArray.Bounds, (Allocator)4);
			strokeField.Init(Origin, DataArray.Bounds, (Allocator)4);
		}
		strokeBase.FlatArray.CopyFrom(DataArray.FlatArray);
		UnsafeUtility.MemSet(NativeArrayUnsafeUtility.GetUnsafePtr<byte>(strokeField.FlatArray), byte.MaxValue, (long)strokeField.FlatArray.Length);
	}

	public unsafe void RestartStroke()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		UnsafeUtility.MemSet(NativeArrayUnsafeUtility.GetUnsafePtr<byte>(strokeField.FlatArray), byte.MaxValue, (long)strokeField.FlatArray.Length);
	}

	public void RevertStroke()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		DataArray.FlatArray.CopyFrom(strokeBase.FlatArray);
	}

	public void InitGrabPayload(in FixedList128Bytes<GrabHandle> handles, float radius)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		if (!grabMovedPayload.IsCreated)
		{
			grabMovedPayload.Init(Origin, DataArray.Bounds, (Allocator)4);
			grabMoved.Init(Origin, DataArray.Bounds, (Allocator)4);
		}
		IJobExtensions.Run<SDFChunkJobs.InitGrabPayloadJob>(new SDFChunkJobs.InitGrabPayloadJob
		{
			Origin = float3.op_Implicit(Origin),
			Handles = handles,
			Radius = radius,
			Payload = strokeField
		});
	}

	public void RebaseGrab()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		Owner.CompleteDataJobs();
		strokeBase.FlatArray.CopyFrom(DataArray.FlatArray);
		strokeField.FlatArray.CopyFrom(grabMovedPayload.FlatArray);
	}

	public JobHandle GenerateGrabChunkData(in FixedList128Bytes<GrabHandle> handles, float radius, JobHandle inputDeps)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		int3 val = DataArray.Bounds - 1;
		int3 val2 = val;
		int3 val3 = int3.zero;
		for (int i = 0; i < handles.Length; i++)
		{
			float3 val4 = handles[i].Centre - float3.op_Implicit(Origin);
			float3 val5 = val4 + handles[i].Offset;
			val2 = math.min(val2, (int3)math.floor(math.min(val4, val5) - radius));
			val3 = math.max(val3, (int3)math.ceil(math.max(val4, val5) + radius));
		}
		val2 = math.max(val2, int3.op_Implicit(0));
		val3 = math.min(val3, val);
		SDFChunkJobs.GrabJob grabJob = new SDFChunkJobs.GrabJob
		{
			Origin = float3.op_Implicit(Origin),
			Handles = handles,
			Radius = radius,
			Min = val2,
			Max = val3,
			Base = strokeBase,
			Payload = strokeField,
			Moved = grabMoved,
			MovedPayload = grabMovedPayload
		};
		inputDeps = IJobParallelForExtensions.ScheduleByRef<SDFChunkJobs.GrabJob>(ref grabJob, DataArray.Depth, 1, inputDeps);
		return ScheduleCleanup(ScheduleRedistanceSlabs(grabMoved, DataArray, _iso, val2, val3, inputDeps));
	}

	private static JobHandle ScheduleRedistanceSlabs(QuantizedFloatData3DArray source, QuantizedFloatData3DArray target, float iso, int3 changedMin, int3 changedMax, JobHandle inputDeps)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		SDFChunkJobs.RedistanceSlabsJob redistanceSlabsJob = new SDFChunkJobs.RedistanceSlabsJob
		{
			Source = source,
			DataArray = target,
			Iso = iso,
			WriteMin = new int3(1),
			WriteMax = int3.zero
		};
		if (math.all(changedMin <= changedMax))
		{
			SDFChunkJobs.RedistanceBoxes(changedMin, changedMax, target.Bounds - 1, out redistanceSlabsJob.WriteMin, out redistanceSlabsJob.WriteMax, out redistanceSlabsJob.ReadMin, out redistanceSlabsJob.ReadMax);
		}
		int num = math.max(redistanceSlabsJob.WriteMax.z - redistanceSlabsJob.WriteMin.z + 1, 1);
		redistanceSlabsJob.SlabDepth = math.max(4, (num + JobsUtility.JobWorkerCount) / (JobsUtility.JobWorkerCount + 1));
		return IJobParallelForExtensions.ScheduleByRef<SDFChunkJobs.RedistanceSlabsJob>(ref redistanceSlabsJob, (target.Depth + redistanceSlabsJob.SlabDepth - 1) / redistanceSlabsJob.SlabDepth, 1, inputDeps);
	}

	public JobHandle GenerateShapeStrokeChunkData(ReadOnly<Shape> mods, bool isAdditive, float smoothing, JobHandle inputDeps)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		inputDeps = ScheduleShapeRun(mods, 0, mods.Length, strokeField, asStrokeStamp: true, inputDeps);
		SDFChunkJobs.CompositeStrokeJob compositeStrokeJob = new SDFChunkJobs.CompositeStrokeJob
		{
			Base = strokeBase.FlatArray,
			Stroke = strokeField.FlatArray,
			DataArray = DataArray,
			IsAdditive = isAdditive,
			Smoothing = smoothing
		};
		inputDeps = IJobExtensions.ScheduleByRef<SDFChunkJobs.CompositeStrokeJob>(ref compositeStrokeJob, inputDeps);
		return ScheduleCleanup(inputDeps);
	}

	public JobHandle ScheduleRedistance(JobHandle inputDeps)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		QuantizedFloatData3DArray dataArray = DataArray;
		dataArray.FlatArray = new NativeArray<byte>(DataArray.FlatArray.Length, (Allocator)3, (NativeArrayOptions)0);
		inputDeps = ScheduleRedistanceSlabs(DataArray, dataArray, _iso, new int3(1), int3.zero, inputDeps);
		inputDeps = ScheduleRedistanceSlabs(dataArray, DataArray, _iso, int3.zero, DataArray.Bounds - 1, inputDeps);
		inputDeps = dataArray.FlatArray.Dispose(inputDeps);
		return ScheduleClearBoundaries(DataArray, _iso, inputDeps);
	}

	private JobHandle ScheduleCleanup(JobHandle inputDeps)
	{
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		if (Owner.HasCarveLimits)
		{
			SDFChunkJobs.ClampToCarveLimitsJob clampToCarveLimitsJob = new SDFChunkJobs.ClampToCarveLimitsJob
			{
				DataArray = DataArray,
				Protection = Owner.Protection.AsReadOnly(),
				Extent = Owner.Extent.AsReadOnly()
			};
			inputDeps = IJobExtensions.ScheduleByRef<SDFChunkJobs.ClampToCarveLimitsJob>(ref clampToCarveLimitsJob, inputDeps);
		}
		SDFChunkJobs.CleanupIslandsJob cleanupIslandsJob = new SDFChunkJobs.CleanupIslandsJob
		{
			DataArray = DataArray,
			Iso = _iso,
			Seed = Owner.FloodFillSeed,
			HasSeed = Owner.HasCarveLimits
		};
		inputDeps = IJobExtensions.ScheduleByRef<SDFChunkJobs.CleanupIslandsJob>(ref cleanupIslandsJob, inputDeps);
		inputDeps = ScheduleClearBoundaries(DataArray, _iso, inputDeps);
		return inputDeps;
	}

	private JobHandle ScheduleShapeRun(ReadOnly<Shape> mods, int start, int end, QuantizedFloatData3DArray target, bool asStrokeStamp, JobHandle inputDeps)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		int num = int.MaxValue;
		int num2 = int.MinValue;
		for (int i = start; i < end; i++)
		{
			Bounds worldFloatBounds = mods[i].GetBounds();
			if (ChunkBoundsSetSpace.Intersects(worldFloatBounds))
			{
				DataArray.ToLocalIntBounds(in worldFloatBounds, out var min, out var max);
				num = math.min(num, min.z);
				num2 = math.max(num2, max.z);
			}
		}
		if (num > num2)
		{
			return inputDeps;
		}
		SDFChunkJobs.CalculateDistanceFieldJob calculateDistanceFieldJob = new SDFChunkJobs.CalculateDistanceFieldJob
		{
			Origin = float3.op_Implicit(Origin),
			ChunkBounds = ChunkBoundsSetSpace,
			Mods = mods,
			Start = start,
			End = end,
			MinZ = num,
			DataArray = target,
			AsStrokeStamp = asStrokeStamp
		};
		return IJobParallelForExtensions.ScheduleByRef<SDFChunkJobs.CalculateDistanceFieldJob>(ref calculateDistanceFieldJob, num2 - num + 1, 1, inputDeps);
	}

	public void OnDestroy()
	{
		Dispose();
	}

	public void Dispose()
	{
		DataArray.Dispose();
		strokeBase.Dispose();
		strokeField.Dispose();
		grabMovedPayload.Dispose();
		grabMoved.Dispose();
	}
}
