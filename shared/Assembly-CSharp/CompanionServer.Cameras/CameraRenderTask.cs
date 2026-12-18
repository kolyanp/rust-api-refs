using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace CompanionServer.Cameras;

public class CameraRenderTask : CustomYieldInstruction, IDisposable
{
	public const int MaxSamplesPerRender = 8192;

	public const int MaxColliders = 512;

	public const int MaxProbes = 128;

	private static readonly Dictionary<(int, int), NativeArray<int2>> _samplePositions = new Dictionary<(int, int), NativeArray<int2>>();

	private NativeArray<RaycastCommand> _raycastCommands;

	private NativeArray<RaycastHit> _raycastHits;

	private NativeArray<EntityId> _colliderIds;

	private NativeArray<byte> _colliderMaterials;

	private NativeArray<int> _raycastOutput;

	private NativeArray<int> _foundCollidersLength;

	private NativeArray<EntityId> _foundColliders;

	private NativeArray<int> _foundPlayersLength;

	private NativeArray<EntityId> _foundPlayers;

	private NativeArray<int> _outputDataLength;

	private NativeArray<byte> _outputData;

	private NativeArray<int> _emptyTopology;

	private NativeArray<RaycastCommand> _probeCommands;

	private NativeArray<RaycastHit> _probeHits;

	private int _probeCount;

	private Nullable _pendingJob;

	private int _sampleCount;

	private int _colliderLength;

	public override bool keepWaiting
	{
		get
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			if (_pendingJob.HasValue)
			{
				JobHandle value = _pendingJob.Value;
				return !value.IsCompleted;
			}
			return false;
		}
	}

	public CameraRenderTask()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		_raycastCommands = new NativeArray<RaycastCommand>(16384, (Allocator)4, (NativeArrayOptions)1);
		_raycastHits = new NativeArray<RaycastHit>(16384, (Allocator)4, (NativeArrayOptions)0);
		_colliderIds = new NativeArray<EntityId>(512, (Allocator)4, (NativeArrayOptions)0);
		_colliderMaterials = new NativeArray<byte>(512, (Allocator)4, (NativeArrayOptions)0);
		_raycastOutput = new NativeArray<int>(8192, (Allocator)4, (NativeArrayOptions)0);
		_foundCollidersLength = new NativeArray<int>(1, (Allocator)4, (NativeArrayOptions)0);
		_foundColliders = new NativeArray<EntityId>(8192, (Allocator)4, (NativeArrayOptions)0);
		_foundPlayersLength = new NativeArray<int>(1, (Allocator)4, (NativeArrayOptions)0);
		_foundPlayers = new NativeArray<EntityId>(8192, (Allocator)4, (NativeArrayOptions)0);
		_outputDataLength = new NativeArray<int>(1, (Allocator)4, (NativeArrayOptions)0);
		_outputData = new NativeArray<byte>(32768, (Allocator)4, (NativeArrayOptions)0);
		_emptyTopology = new NativeArray<int>(1, (Allocator)4, (NativeArrayOptions)1);
		_probeCommands = new NativeArray<RaycastCommand>(128, (Allocator)4, (NativeArrayOptions)1);
		_probeHits = new NativeArray<RaycastHit>(128, (Allocator)4, (NativeArrayOptions)0);
	}

	~CameraRenderTask()
	{
		try
		{
			Dispose();
		}
		finally
		{
			((object)this).Finalize();
		}
	}

	public void Dispose()
	{
		_raycastCommands.Dispose();
		_raycastHits.Dispose();
		_colliderIds.Dispose();
		_colliderMaterials.Dispose();
		_raycastOutput.Dispose();
		_foundCollidersLength.Dispose();
		_foundColliders.Dispose();
		_foundPlayersLength.Dispose();
		_foundPlayers.Dispose();
		_outputDataLength.Dispose();
		_outputData.Dispose();
		_emptyTopology.Dispose();
		_probeCommands.Dispose();
		_probeHits.Dispose();
	}

	public void Reset()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		if (_pendingJob.HasValue)
		{
			JobHandle value = _pendingJob.Value;
			if (!value.IsCompleted)
			{
				Debug.LogWarning((object)"CameraRenderTask is resetting before completion! This will cause it to synchronously block for completion.");
			}
			value = _pendingJob.Value;
			value.Complete();
		}
		_pendingJob = null;
		_sampleCount = 0;
		_probeCount = 0;
	}

	public int Start(int width, int height, float verticalFov, float nearPlane, float farPlane, int layerMask, int playerLayerMask, float playerDistance, in Matrix4x4 transf, int sampleCount, int sampleOffset, float sampleJitter, uint jitterSeed, Dictionary<EntityId, (byte MaterialIndex, int Age)> knownColliders, List<Vector3> probeTargets = null)
	{
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_022f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_028c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_029f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0316: Unknown result type (might be due to invalid IL or missing references)
		//IL_0320: Unknown result type (might be due to invalid IL or missing references)
		//IL_0325: Unknown result type (might be due to invalid IL or missing references)
		//IL_033f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0336: Unknown result type (might be due to invalid IL or missing references)
		//IL_0344: Unknown result type (might be due to invalid IL or missing references)
		//IL_0356: Unknown result type (might be due to invalid IL or missing references)
		//IL_035b: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0372: Unknown result type (might be due to invalid IL or missing references)
		//IL_0386: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_039f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03db: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0401: Unknown result type (might be due to invalid IL or missing references)
		//IL_0406: Unknown result type (might be due to invalid IL or missing references)
		//IL_040e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Unknown result type (might be due to invalid IL or missing references)
		//IL_041b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_0428: Unknown result type (might be due to invalid IL or missing references)
		//IL_042d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0480: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Unknown result type (might be due to invalid IL or missing references)
		//IL_048d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0492: Unknown result type (might be due to invalid IL or missing references)
		//IL_049a: Unknown result type (might be due to invalid IL or missing references)
		//IL_049f: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_04af: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04da: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0503: Unknown result type (might be due to invalid IL or missing references)
		//IL_0505: Unknown result type (might be due to invalid IL or missing references)
		//IL_0507: Unknown result type (might be due to invalid IL or missing references)
		//IL_050c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0511: Unknown result type (might be due to invalid IL or missing references)
		//IL_0515: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Unknown result type (might be due to invalid IL or missing references)
		//IL_051c: Unknown result type (might be due to invalid IL or missing references)
		//IL_051e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0520: Unknown result type (might be due to invalid IL or missing references)
		//IL_0525: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Unknown result type (might be due to invalid IL or missing references)
		//IL_052a: Unknown result type (might be due to invalid IL or missing references)
		//IL_052c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0562: Unknown result type (might be due to invalid IL or missing references)
		//IL_0567: Unknown result type (might be due to invalid IL or missing references)
		//IL_0568: Unknown result type (might be due to invalid IL or missing references)
		//IL_056d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0571: Unknown result type (might be due to invalid IL or missing references)
		//IL_0576: Unknown result type (might be due to invalid IL or missing references)
		//IL_0578: Unknown result type (might be due to invalid IL or missing references)
		//IL_0579: Unknown result type (might be due to invalid IL or missing references)
		//IL_057d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0582: Unknown result type (might be due to invalid IL or missing references)
		//IL_0587: Unknown result type (might be due to invalid IL or missing references)
		//IL_0591: Unknown result type (might be due to invalid IL or missing references)
		//IL_0593: Unknown result type (might be due to invalid IL or missing references)
		//IL_0597: Unknown result type (might be due to invalid IL or missing references)
		//IL_059c: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_05dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_05f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0604: Unknown result type (might be due to invalid IL or missing references)
		//IL_060d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0612: Unknown result type (might be due to invalid IL or missing references)
		//IL_0614: Unknown result type (might be due to invalid IL or missing references)
		if (sampleCount <= 0 || sampleCount > 8192)
		{
			throw new ArgumentOutOfRangeException("sampleCount");
		}
		if (sampleOffset < 0)
		{
			throw new ArgumentOutOfRangeException("sampleOffset");
		}
		if (knownColliders == null)
		{
			throw new ArgumentNullException("knownColliders");
		}
		if (knownColliders.Count > 512)
		{
			throw new ArgumentException("Too many colliders", "knownColliders");
		}
		if (_pendingJob.HasValue)
		{
			throw new InvalidOperationException("A render job was already started for this instance.");
		}
		_sampleCount = sampleCount;
		_colliderLength = knownColliders.Count;
		int num = 0;
		foreach (KeyValuePair<EntityId, (byte, int)> knownCollider in knownColliders)
		{
			_colliderIds[num] = knownCollider.Key;
			_colliderMaterials[num] = knownCollider.Value.Item1;
			num++;
		}
		NativeArray<int2> samplePositions = GetSamplePositions(width, height);
		_foundCollidersLength[0] = 0;
		_foundPlayersLength[0] = 0;
		RaycastBufferSetupJob raycastBufferSetupJob = new RaycastBufferSetupJob
		{
			colliderIds = _colliderIds.GetSubArray(0, _colliderLength),
			colliderMaterials = _colliderMaterials.GetSubArray(0, _colliderLength)
		};
		Vector3 position = transf.GetPosition();
		Quaternion rotation = transf.rotation;
		RaycastRaySetupJob raycastRaySetupJob = new RaycastRaySetupJob
		{
			res = new float2((float)width, (float)height),
			halfRes = new float2((float)width / 2f, (float)height / 2f),
			aspectRatio = (float)width / (float)height,
			worldHeight = 2f * Mathf.Tan(MathF.PI / 360f * verticalFov),
			cameraPos = float3.op_Implicit(position),
			cameraRot = quaternion.op_Implicit(rotation),
			nearPlane = nearPlane,
			farPlane = farPlane,
			layerMask = layerMask,
			playerLayerMask = playerLayerMask,
			playerDistance = playerDistance,
			samplePositions = samplePositions,
			sampleOffset = sampleOffset % samplePositions.Length,
			sampleJitter = sampleJitter,
			jitterSeed = jitterSeed,
			raycastCommands = _raycastCommands.GetSubArray(0, sampleCount * 2)
		};
		float oceanLevel = WaterSystem.OceanLevel;
		TerrainTopologyMap topologyMap = TerrainMeta.TopologyMap;
		bool flag = (Object)(object)topologyMap != (Object)null;
		TerrainTopologyMap.TopologyQueryStructure topologyQueryStructure = (flag ? topologyMap.GetQueryStructure() : default(TerrainTopologyMap.TopologyQueryStructure));
		bool flag2 = flag && topologyQueryStructure.source.IsCreated && position.y > oceanLevel;
		Vector3 val = rotation * Vector3.forward;
		RaycastRayProcessingJob raycastRayProcessingJob = new RaycastRayProcessingJob
		{
			cameraForward = float3.op_Implicit(-val),
			farPlane = farPlane,
			oceanEnabled = flag2,
			oceanLevel = oceanLevel,
			oceanTopologyMask = 384,
			topologyRes = ((!flag2) ? 1 : topologyQueryStructure.res),
			topologyOrigin = new float2(TerrainMeta.Position.x, TerrainMeta.Position.z),
			topologyOneOverSize = new float2(TerrainMeta.OneOverSize.x, TerrainMeta.OneOverSize.z),
			topology = (flag2 ? topologyQueryStructure.source : _emptyTopology.AsReadOnly()),
			raycastCommands = _raycastCommands.GetSubArray(0, sampleCount * 2),
			raycastHits = _raycastHits.GetSubArray(0, sampleCount * 2),
			colliderIds = _colliderIds.GetSubArray(0, _colliderLength),
			colliderMaterials = _colliderMaterials.GetSubArray(0, _colliderLength),
			outputs = _raycastOutput.GetSubArray(0, sampleCount),
			foundCollidersIndex = _foundCollidersLength,
			foundColliders = _foundColliders,
			foundPlayersIndex = _foundPlayersLength,
			foundPlayers = _foundPlayers
		};
		RaycastColliderProcessingJob raycastColliderProcessingJob = new RaycastColliderProcessingJob
		{
			foundCollidersLength = _foundCollidersLength,
			foundColliders = _foundColliders,
			foundPlayersLength = _foundPlayersLength,
			foundPlayers = _foundPlayers
		};
		RaycastOutputRangeCodeJob raycastOutputRangeCodeJob = new RaycastOutputRangeCodeJob
		{
			sampleOffset = raycastRaySetupJob.sampleOffset,
			cycleLength = samplePositions.Length,
			tilesX = RaycastSamplePositionsJob.TilesX(width),
			tilesPerPhase = RaycastSamplePositionsJob.TilesPerPhase(width, height),
			rayOutputs = _raycastOutput.GetSubArray(0, sampleCount),
			dataLength = _outputDataLength,
			data = _outputData
		};
		JobHandle val2 = IJobExtensions.Schedule<RaycastBufferSetupJob>(raycastBufferSetupJob, default(JobHandle));
		JobHandle val3 = IJobParallelForExtensions.Schedule<RaycastRaySetupJob>(raycastRaySetupJob, sampleCount, 100, default(JobHandle));
		JobHandle val4 = RaycastCommand.ScheduleBatch(_raycastCommands.GetSubArray(0, sampleCount * 2), _raycastHits.GetSubArray(0, sampleCount * 2), 200, val3);
		JobHandle val5 = IJobParallelForExtensions.Schedule<RaycastRayProcessingJob>(raycastRayProcessingJob, sampleCount, 100, JobHandle.CombineDependencies(val2, val4));
		JobHandle val6 = IJobExtensions.Schedule<RaycastColliderProcessingJob>(raycastColliderProcessingJob, val5);
		JobHandle val7 = IJobExtensions.Schedule<RaycastOutputRangeCodeJob>(raycastOutputRangeCodeJob, val5);
		_pendingJob = JobHandle.CombineDependencies(val7, val6);
		_probeCount = Mathf.Min(probeTargets?.Count ?? 0, 128);
		for (int i = 0; i < _probeCount; i++)
		{
			Vector3 val8 = probeTargets[i] - position;
			Vector3 normalized = val8.normalized;
			Vector3 val9 = position + normalized * nearPlane;
			_probeCommands[i] = new RaycastCommand(val9, normalized, RaycastRaySetupJob.Query(layerMask), Vector3.Distance(val9, probeTargets[i]));
		}
		if (_probeCount > 0)
		{
			JobHandle val10 = RaycastCommand.ScheduleBatch(_probeCommands.GetSubArray(0, _probeCount), _probeHits.GetSubArray(0, _probeCount), 32, default(JobHandle));
			_pendingJob = JobHandle.CombineDependencies(_pendingJob.Value, val10);
		}
		return (sampleOffset + sampleCount) % samplePositions.Length;
	}

	public int ExtractRayData(byte[] buffer, List<EntityId> foundColliderIds = null, List<EntityId> foundPlayerColliderIds = null)
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		if (buffer == null)
		{
			throw new ArgumentNullException("buffer");
		}
		int num = _sampleCount * 4;
		if (buffer.Length < num)
		{
			throw new ArgumentException("Output buffer is not large enough to hold all the ray data", "buffer");
		}
		if (!_pendingJob.HasValue)
		{
			throw new InvalidOperationException("Job was not started for this CameraRenderTask");
		}
		JobHandle value = _pendingJob.Value;
		if (!value.IsCompleted)
		{
			Debug.LogWarning((object)"Trying to extract ray data from CameraRenderTask before completion! This will cause it to synchronously block for completion.");
		}
		value = _pendingJob.Value;
		value.Complete();
		int num2 = _outputDataLength[0];
		NativeArray<byte>.Copy(_outputData.GetSubArray(0, num2), buffer, num2);
		if (foundColliderIds != null)
		{
			foundColliderIds.Clear();
			int num3 = _foundCollidersLength[0];
			for (int i = 0; i < num3; i++)
			{
				foundColliderIds.Add(_foundColliders[i]);
			}
		}
		if (foundPlayerColliderIds != null)
		{
			foundPlayerColliderIds.Clear();
			int num4 = _foundPlayersLength[0];
			for (int j = 0; j < num4; j++)
			{
				foundPlayerColliderIds.Add(_foundPlayers[j]);
			}
		}
		return num2;
	}

	public bool GetProbeHit(int index, out EntityId colliderId)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		if (index < 0 || index >= _probeCount)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		RaycastHit val = _probeHits[index];
		colliderId = val.colliderEntityId;
		return colliderId != EntityId.None;
	}

	private static NativeArray<int2> GetSamplePositions(int width, int height)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		if (width <= 0)
		{
			throw new ArgumentOutOfRangeException("width");
		}
		if (height <= 0)
		{
			throw new ArgumentOutOfRangeException("height");
		}
		(int, int) key = (width, height);
		if (_samplePositions.TryGetValue(key, out var value))
		{
			return value;
		}
		value = new NativeArray<int2>(RaycastSamplePositionsJob.TilesPerPhase(width, height) * 20, (Allocator)4, (NativeArrayOptions)0);
		IJobExtensions.Run<RaycastSamplePositionsJob>(new RaycastSamplePositionsJob
		{
			res = new int2(width, height),
			positions = value
		});
		_samplePositions.Add(key, value);
		return value;
	}

	public static void FreeCachedSamplePositions()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		foreach (KeyValuePair<(int, int), NativeArray<int2>> samplePosition in _samplePositions)
		{
			samplePosition.Value.Dispose();
		}
		_samplePositions.Clear();
	}
}
