using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using ConVar;
using Facepunch;
using Rust.Ai.Gen2.Nav;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Jobs;

namespace Rust.Ai.Gen2;

public class RustNavMeshAgent : EntityComponent<BaseEntity>, IServerComponent, ResettableFloat.IOwner
{
	public enum ArrivalOutcome
	{
		None,
		Docking,
		Docked,
		Aborted
	}

	internal struct PathFollowingSpeed
	{
		public float current;

		public float desired;

		public float acceleration;

		public float deceleration;

		public float emergencyDeceleration;

		public float walkSpeed;

		public float brakeFloor;

		public float slowDownRadius;

		public float remaining;

		public float stopping;

		public byte unityBraking;

		public byte autoBraking;

		public float Advance(float dt, out byte adjustment)
		{
			adjustment = 0;
			bool flag = autoBraking != 0;
			if (unityBraking != 0)
			{
				if (flag && remaining < slowDownRadius && remaining * desired < slowDownRadius * current)
				{
					adjustment = 1;
					return Mathf.Max(0f, current - dt * current * current / (2f * Mathf.Max(remaining, 0.001f)));
				}
				flag = false;
			}
			if (flag && remaining - stopping < GetBrakingDistance(current, deceleration))
			{
				adjustment = 1;
				return Mathf.Max(brakeFloor, current - deceleration * dt);
			}
			if (current > desired)
			{
				adjustment = 2;
				float num = (current - desired) / deceleration;
				float num2 = ((current > walkSpeed && num > 1f) ? emergencyDeceleration : deceleration);
				return Mathf.Max(desired, current - num2 * dt);
			}
			if (current < desired)
			{
				adjustment = 3;
				return Mathf.Min(desired, current + acceleration * dt);
			}
			return current;
		}
	}

	internal struct AgentRow
	{
		public NavVector3 positionNS;

		public NavVector3 previousPositionNS;

		public NavVector3 velocityNS;

		public PathFollowingSpeed speed;

		public byte settled;

		public byte stepsFromRow;

		public byte followingPath;

		public byte followingCurve;

		public byte isStopped;

		public byte paused;

		public byte hasOverrideDirection;

		public byte lastArrival;

		public byte stepFlags;

		public byte stepPathFlags;

		public byte opensDoors;

		public byte hasSteeringForward;

		public byte eyesLead;

		public byte keepsOffWalls;

		public byte faceInStep;

		public byte facesOverride;

		public byte updatesRotation;

		public float angularSpeed;

		public NavVector3 steeringForwardNS;

		public IntPtr navmesh;

		public IntPtr corridor;

		public ulong polyRef;

		public NavVector3 corner0;

		public NavVector3 corner1;

		public NavVector3 lastCornerPullPositionNS;

		public Quaternion rotation;

		public Vector3 worldPosition;

		public Vector3 waypoint;

		public Vector3 destination;

		public Vector3 optimizeTarget;

		public Vector3 forward;

		public Vector3 overrideDirectionWS;

		public float maxDegreesDelta;

		public float deviation;

		public float turnRadius;

		public float baseOffset;

		public float dampVelocity;

		public float remainingCornerTailDistance;

		public float lastCornerPullTime;

		public float stoppingDistanceOverride;

		public int moved;

		public int cornerCount;

		public int checkedEpoch;

		public int anchorCheckedTileDataVersion;

		public uint lastCheckedFlagStamp;

		public ushort space;

		public byte flags;

		public byte pathFlags;

		public byte adjustment;

		public byte outcome;

		public byte cornersDirty;

		public byte lastCornerIsEnd;

		public byte lastCheckedNpcDoors;
	}

	internal struct SwimState
	{
		public float target;

		public float floor;

		public float sampledX;

		public float sampledZ;

		public byte swimming;
	}

	internal struct ArrivalState
	{
		public PoseCurve curve;

		public NavVector3 standNS;

		public NavVector3 forwardNS;

		public float laneLength;

		public float nextCurvePlan;

		public float curveDistance;

		public float curveSpeed;

		public int curveReplansLeft;
	}

	private struct LandedStep
	{
		public RustNavMeshAgent agent;

		public Vector3 forward;

		public Vector3 worldPosition;

		public int moved;

		public byte flags;

		public byte adjustment;

		public byte outcome;
	}

	public enum Speeds
	{
		Sneak,
		Walk,
		Jog,
		Run,
		Sprint,
		FullSprint
	}

	internal struct StepFrame
	{
		public float deltaTime;

		public float time;

		public int navmeshEpoch;
	}

	[BurstCompile(CompileSynchronously = true)]
	internal struct MovementTransformJob : IJobParallelForTransform
	{
		[NativeDisableParallelForRestriction]
		public NativeArray<AgentRow> rows;

		[ReadOnly]
		public NativeArray<byte> pending;

		[ReadOnly]
		[NativeDisableParallelForRestriction]
		public NativeArray<IntPtr> queries;

		[ReadOnly]
		[NativeDisableParallelForRestriction]
		public NativeArray<float4x4> spaces;

		[NativeDisableUnsafePtrRestriction]
		public unsafe BodyWalls* bodies;

		[NativeDisableUnsafePtrRestriction]
		public unsafe SwimState* swims;

		public StepFrame frame;

		[NativeSetThreadIndex]
		private int threadIndex;

		public unsafe void Execute(int index, TransformAccess transform)
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_0108: Unknown result type (might be due to invalid IL or missing references)
			//IL_010d: Unknown result type (might be due to invalid IL or missing references)
			//IL_014d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0136: Unknown result type (might be due to invalid IL or missing references)
			//IL_0126: Unknown result type (might be due to invalid IL or missing references)
			//IL_012b: Unknown result type (might be due to invalid IL or missing references)
			if (pending[index] == 0)
			{
				return;
			}
			ref AgentRow reference = ref UnsafeUtility.ArrayElementAsRef<AgentRow>(NativeArrayUnsafeUtility.GetUnsafePtr<AgentRow>(rows), index);
			if (reference.flags == 0 || !transform.isValid)
			{
				return;
			}
			float4x4 navToWorld = ((reference.space == 0) ? float4x4.identity : spaces[reference.space - 1]);
			IntPtr query = (((reference.flags & 0x88) != 0) ? queries[threadIndex] : IntPtr.Zero);
			bool flag = (reference.flags & 0x10) != 0;
			float currentY = (flag ? transform.position.y : 0f);
			SwimState swim = ((flag && swims != null) ? swims[index] : default(SwimState));
			BodyWalls* body = ((bodies != null) ? (bodies + index) : null);
			Quaternion val = ResolveMovement(ref reference, query, body, in swim, transform.rotation, currentY, in navToWorld, in frame);
			if ((reference.flags & 1) != 0)
			{
				if ((reference.flags & 2) != 0)
				{
					transform.SetPositionAndRotation(reference.worldPosition, val);
				}
				else
				{
					transform.position = reference.worldPosition;
				}
			}
			else if ((reference.flags & 2) != 0)
			{
				transform.rotation = val;
			}
		}
	}

	internal struct BodyWalls
	{
		public unsafe fixed float segments[80];

		public unsafe fixed uint tiles[12];

		public float2 centre;

		public IntPtr navmesh;

		public float front;

		public float back;

		public float halfWidth;

		public int count;

		public int tileCount;

		public int tileVersion;

		public uint stamp;

		public TurnRound turnRound;
	}

	internal struct TurnRound
	{
		public float side;

		public float share;

		public float left;
	}

	public bool letUnityMoveAgentIfPossible = true;

	public bool repairCorridorTrails;

	private static ListHashSet<RustNavMeshAgent> enabledComponents = new ListHashSet<RustNavMeshAgent>();

	private static RustNavMeshPath tempPath = new RustNavMeshPath();

	private static RustNavMeshPath scratchPath = new RustNavMeshPath();

	private RustNavMeshPath CurPathNS = new RustNavMeshPath();

	private Transform cachedTransform;

	private BaseEntity cachedEntity;

	private IntPtr corridor;

	private const float CorridorOptimizationRange = 20f;

	private const float CornerRepullDistance = 0.25f;

	private const float SteeringCornerRepullMoveDistance = 0.35f;

	private const float SteeringCornerRepullMaxInterval = 0.25f;

	private static float tickTime;

	private static int seenNavmeshHandleEpoch;

	private static int seenTileDataEpoch;

	private bool steppedOffCorridor;

	private RustNavmesh boundNavmesh;

	[NonSerialized]
	public readonly List<NavVector3> lastValidPath = new List<NavVector3>();

	private bool isScientist;

	private bool npcDoorsOpenForEntity;

	private SenseComponent senses;

	private const float ReachSnapRange = 1f;

	private const float ReachSnapHeight = 2f;

	private const float ReachSnapClimb = 0.75f;

	private const float ReachSnapDropRange = 0.35f;

	private const float StraightPathEndSlack = 0.01f;

	[Header("Base fields")]
	[SerializeField]
	private int _agentTypeID;

	[SerializeField]
	private float _baseOffset;

	[SerializeField]
	private float _desiredSpeed;

	[SerializeField]
	private float _angularSpeed;

	[SerializeField]
	public ResettableFloat _acceleration = new ResettableFloat(10f);

	[SerializeField]
	private float _stoppingDistance;

	[SerializeField]
	private bool _autoBraking;

	[SerializeField]
	private float _height;

	[SerializeField]
	private int _avoidancePriority;

	[SerializeField]
	private int _areaMask;

	[SerializeField]
	private bool _updatePosition = true;

	[SerializeField]
	private bool _updateRotation = true;

	private ObstacleAvoidanceType _obstacleAvoidanceType;

	private const float FindClosestEdgeMaxRadius = 10f;

	private const float MovingTargetPatchMaxDistance = 3f;

	private const float MovingTargetFullReplanInterval = 1f;

	private float lastFullPlanTime = float.NegativeInfinity;

	private const float CurvePlanningRange = 5f;

	private const float CurveOnMesh = 0.05f;

	private const int CurveReplans = 2;

	private static readonly float[] CurveTurnRadiusScales = new float[3] { 1f, 0.5f, 0.25f };

	private const float CurveMostTurning = 4.712389f;

	private const float NoLaneMostTurning = MathF.PI / 2f;

	private const float CurvePlanInterval = 0.25f;

	private const float CurveSampleSpacing = 0.3f;

	private const float CurveMinimumStraight = 1f;

	private const float CurveDeceleration = 1.5f;

	private const float CurveCreepSpeed = 0.15f;

	private const float CurveAllowedDrift = 0.3f;

	private const float HandoverMargin = 0.5f;

	private const float DockedSideways = 0.3f;

	private const float DockedAlong = 0.3f;

	private const float DockedHeading = 25f;

	private const float SameArrival = 0.05f;

	[Header("Doors")]
	public bool canOpenDoors;

	internal const byte PathFollowingUpdateFlag = 8;

	internal const byte PathSteering = 1;

	private const byte PathClampStep = 2;

	internal const byte PathAutoBraking = 4;

	internal const byte PathCachedForward = 8;

	internal const byte PathOptimize = 16;

	private const int CorridorSteppedOff = 2;

	private const byte PathNpcDoorsWillOpen = 32;

	internal const byte PathDecideInStep = 128;

	internal const byte OutcomePathEnded = 1;

	internal const byte OutcomePulledCorners = 2;

	private const byte OutcomeCorridorInvalid = 4;

	private static IntPtr[] movementQueries;

	private HashSet<object> pausingSources = new HashSet<object>();

	private static AgentRow[] rows;

	private static byte[] slotPending;

	private static SwimState[] slotSwims;

	private static ArrivalState[] slotArrivals;

	private static LandedStep[] landedSteps;

	private static int slotGeneration;

	[NonSerialized]
	private AgentRow shadowRow = NewRow();

	[NonSerialized]
	private ArrivalState shadowArrival;

	private const byte QueuedByTick = 1;

	private const byte QueuedFromRow = 2;

	[Header("Movement speed")]
	public float sneakSpeed = 0.6f;

	public float walkSpeed = 0.89f;

	public float jogSpeed = 2.45f;

	public float runSpeed = 4.4f;

	public float sprintSpeed = 6f;

	public float fullSprintSpeed = 9f;

	[Tooltip("Slowest gait this species has an animation for. A shared state may ask for something slower, but with no clip authored at that speed it reads as sliding - livestock have no sneak, for instance.")]
	public Speeds minimumGait;

	public ResettableFloat deceleration = new ResettableFloat(2f);

	public float emergencyDeceleration = 10f;

	private float _agentTypeRadius = -1f;

	[NonSerialized]
	[Tooltip("Gaits to shift whatever is asked for. Positive drops it, so an old animal jogs where it used to run. Negative raises it, which is how a calf keeps up: the clips are shared with its mother, so at her gait the same animation carries its shorter legs along far too slowly.")]
	public int gaitPenalty;

	[Header("Steering")]
	public bool canSteer = true;

	public float maxTurnRadius = 2f;

	private const float SteerToRestStep = 0.25f;

	private const int SteerToRestSteps = 64;

	[Header("Swimming")]
	public bool canSwim;

	public float swimSpeed = 0.6f;

	public float swimSprintSpeed = 0.89f;

	public ResettableFloat desiredSwimDepth = new ResettableFloat(0.7f);

	private const float WaterResampleDistance = 0.5f;

	[Header("Terrain Preferences")]
	public Enum preferedTopology = (Enum)537002081;

	public Enum preferedBiome = (Enum)15;

	internal const byte PositionUpdate = 1;

	internal const byte RotationUpdate = 2;

	private const byte InterpolateRotation = 4;

	private const byte SwimUpdate = 16;

	private const byte StartFromRotation = 32;

	private const byte KeepRotation = 64;

	private const byte DeltaMoveUpdate = 128;

	private const byte MovementUpdates = 136;

	private const byte FacingUpdates = 102;

	private const ushort UnresolvedSpace = ushort.MaxValue;

	private const int MinimumTransformBatch = 32;

	private static TransformAccessArray movementTransforms;

	private static RustNavMeshAgent[] residentAgents;

	private static int residentCount;

	private static IndependantNavmesh[] spaceNavmeshes;

	private static float4x4[] spaceMatrices;

	private static int spaceCount;

	private static bool transformBatchActive;

	private static int pendingTransformUpdates;

	private bool inEnabledSet;

	private bool placedWhilePaused;

	private int transformSlot = -1;

	[Tooltip("Steers so the whole body, the entity's bounds, stays inside the navmesh walls rather than only its pivot.")]
	public bool keepBodyOffWalls;

	internal const byte PathBodyOffWalls = 64;

	private const int BodyWallSegments = 16;

	private const int BodyWallTiles = 12;

	private const float BodyWallRefreshDistance = 0.5f;

	private const float BodyLookaheadSeconds = 0.3f;

	private const float BodyMaxLookahead = 0.5f;

	private const float BodyTightestTurnRadius = 0.75f;

	private const float BodySlowestTurnDegrees = 90f;

	private const float BodySlowestStep = 0.25f;

	private const float BodyStuckStep = 0.1f;

	private const int BodySearchAngles = 5;

	private const int BodyGentlestTurnShare = 8;

	private const float BodyTurnOutClearance = 0.04f;

	private const float BodyClearance = 0.02f;

	private const float BodyTouchDistance = 0.01f;

	private const int BodyTurnSamples = 16;

	private const float BodyTurnRoundSampleDegrees = 15f;

	private const float BoxOutlineSpacing = 0.1f;

	private static BodyWalls[] slotBodies;

	private Transform AgentTransform => cachedTransform ?? (cachedTransform = ((Component)this).transform);

	private bool HasLiveEntity
	{
		get
		{
			if (cachedEntity != null)
			{
				return cachedEntity.net != null;
			}
			return false;
		}
	}

	private static bool TicksFromRows => true;

	public IndependantNavmesh independantNavmesh { get; private set; }

	public bool HasValidIndependantNavmesh
	{
		get
		{
			if ((Object)(object)independantNavmesh != (Object)null && independantNavmesh.Navmesh != null)
			{
				return independantNavmesh.Navmesh.IsBuilt();
			}
			return false;
		}
	}

	public bool IsNavMeshBuilt
	{
		get
		{
			if (boundNavmesh == null || !boundNavmesh.IsValid())
			{
				TryBindNavmesh();
			}
			if (boundNavmesh != null)
			{
				return boundNavmesh.IsBuilt();
			}
			return false;
		}
	}

	public bool npcDoorsWillOpen
	{
		get
		{
			if (!canOpenDoors)
			{
				return npcDoorsOpenForEntity;
			}
			return true;
		}
	}

	public NavVector3 forward
	{
		get
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			return WorldToNavDirection(((Component)baseEntity).transform.forward);
		}
	}

	public NavVector3 right
	{
		get
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			return WorldToNavDirection(((Component)baseEntity).transform.right);
		}
	}

	public NavVector3 up
	{
		get
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			return WorldToNavDirection(((Component)baseEntity).transform.up);
		}
	}

	public int agentTypeID
	{
		get
		{
			return _agentTypeID;
		}
		set
		{
			_agentTypeID = value;
		}
	}

	public int areaMask
	{
		get
		{
			return _areaMask;
		}
		set
		{
			_areaMask = value;
		}
	}

	public float speed
	{
		get
		{
			return _desiredSpeed;
		}
		set
		{
			SetStepSetting(ref _desiredSpeed, value);
		}
	}

	public float angularSpeed
	{
		get
		{
			return _angularSpeed;
		}
		set
		{
			SetStepSetting(ref _angularSpeed, value);
		}
	}

	public float acceleration
	{
		get
		{
			return _acceleration.Value;
		}
		set
		{
			_acceleration.Value = value;
			if (letUnityMoveAgentIfPossible)
			{
				deceleration.Value = value;
			}
		}
	}

	public bool updatePosition
	{
		get
		{
			return _updatePosition;
		}
		set
		{
			_updatePosition = value;
			RowIsStale();
		}
	}

	public bool updateRotation
	{
		get
		{
			return _updateRotation;
		}
		set
		{
			_updateRotation = value;
			RowIsStale();
		}
	}

	public float stoppingDistance
	{
		get
		{
			return _stoppingDistance;
		}
		set
		{
			SetStepSetting(ref _stoppingDistance, value);
		}
	}

	public float currentStoppingDistance
	{
		get
		{
			if (!(_stoppingDistanceOverride >= 0f))
			{
				return _stoppingDistance;
			}
			return _stoppingDistanceOverride;
		}
	}

	public float height
	{
		get
		{
			return _height;
		}
		set
		{
			_height = value;
		}
	}

	public ObstacleAvoidanceType obstacleAvoidanceType
	{
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return _obstacleAvoidanceType;
		}
		set
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			_obstacleAvoidanceType = value;
		}
	}

	public int avoidancePriority
	{
		get
		{
			return _avoidancePriority;
		}
		set
		{
			_avoidancePriority = value;
		}
	}

	public bool isStopped
	{
		get
		{
			return _isStopped;
		}
		set
		{
			if (_isStopped != value)
			{
				_isStopped = value;
				RowIsStale();
			}
		}
	}

	public bool autoBraking
	{
		get
		{
			return _autoBraking;
		}
		set
		{
			if (_autoBraking != value)
			{
				_autoBraking = value;
				RowIsStale();
			}
		}
	}

	public float baseOffset
	{
		get
		{
			return _baseOffset;
		}
		set
		{
			SetStepSetting(ref _baseOffset, value);
		}
	}

	public Vector3 nextPositionWS
	{
		get
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return NavToWorldSpace(nextPosition);
		}
	}

	public NavVector3 nextPosition
	{
		get
		{
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			if (currentPolyRef == 0L)
			{
				return WorldToNavSpace(AgentTransform.position);
			}
			return _nextPositionNS;
		}
	}

	public NavMeshPathStatus pathStatus
	{
		get
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			if (!hasPath)
			{
				return (NavMeshPathStatus)2;
			}
			return CurPathNS.status;
		}
	}

	public NavVector3 steeringTarget
	{
		get
		{
			if (Row.cornerCount <= 0)
			{
				return _nextPositionNS;
			}
			return Row.corner0;
		}
	}

	public NavVector3 velocity => _velocityNS;

	public Vector3 desiredVelocityWS
	{
		get
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return NavToWorldDirection(desiredVelocity);
		}
	}

	public NavVector3 desiredVelocity => velocity;

	public bool hasPath
	{
		get
		{
			if (!followingPath)
			{
				return followingCurve;
			}
			return true;
		}
	}

	public Vector3 destinationWS
	{
		get
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			return NavToWorldSpace(destination);
		}
	}

	public NavVector3 destination
	{
		get
		{
			if (!hasPath)
			{
				return _nextPositionNS;
			}
			return CurPathNS.GetDestinationNS();
		}
		set
		{
			SetDestination(value);
		}
	}

	public float remainingDistance
	{
		get
		{
			using (TimeWarning.New("RustNavMeshAgent.remainingDistance"))
			{
				if (!hasPath)
				{
					return 0f;
				}
				if (Row.cornerCount > 0)
				{
					return RemainingAlongCorners(in Row);
				}
				return CurPathNS.GetPathLength();
			}
		}
	}

	public bool isOnNavMesh
	{
		get
		{
			using (TimeWarning.New("RustNavMeshAgent.isOnNavMesh"))
			{
				ulong num = currentPolyRef;
				if (num == 0L)
				{
					TryBindNavmesh();
				}
				else if (boundNavmesh != null && boundNavmesh.IsValidPolyRef(num))
				{
					return true;
				}
				NavHit hitNS;
				return SamplePosition(_nextPositionNS, out hitNS, 2f, debugDraw: false);
			}
		}
	}

	public NpcRandom Rng => NpcRandom.Of(baseEntity);

	public ulong CurrentPolyRef => currentPolyRef;

	public int NavmeshChangeVersion
	{
		get
		{
			if (boundNavmesh == null)
			{
				return 0;
			}
			return boundNavmesh.TileChangeVersion;
		}
	}

	public RustNavmesh BoundNavmesh => boundNavmesh;

	private bool CorridorCheckIsDue => Row.checkedEpoch != RustNavmesh.ChangeEpoch;

	private bool HasStaleAnchor
	{
		get
		{
			if (!followingPath || CorridorCheckIsDue)
			{
				return !boundNavmesh.IsValidPolyRef(currentPolyRef);
			}
			return false;
		}
	}

	private bool OnMovingNavmesh
	{
		get
		{
			if (OnNavmeshThatCanMove)
			{
				return HasValidIndependantNavmesh;
			}
			return false;
		}
	}

	private bool OnNavmeshThatCanMove
	{
		get
		{
			if (independantNavmesh != null)
			{
				return independantNavmesh.canMove;
			}
			return false;
		}
	}

	public ArrivalOutcome LastArrival
	{
		get
		{
			return (ArrivalOutcome)Row.lastArrival;
		}
		private set
		{
			Row.lastArrival = (byte)value;
		}
	}

	private bool hasArrival => LastArrival == ArrivalOutcome.Docking;

	public bool CanArriveFacing => IsSteering;

	private NavVector3 Heading => ((HasPendingTransform && hasCachedSteeringForward) ? cachedSteeringForwardNS : forward).Flat();

	public bool IsJumping
	{
		get
		{
			return baseEntity.HasFlag(BaseEntity.Flags.Reserved2);
		}
		set
		{
			using BaseEntity.FlagsUpdateScope flagsUpdateScope = baseEntity.StartSetFlags(BaseEntity.FlagsUpdateMode.SendNetworkUpdate);
			flagsUpdateScope.Set(BaseEntity.Flags.Reserved2, value);
		}
	}

	public bool IsPaused
	{
		get
		{
			if (Row.paused == 0)
			{
				return false;
			}
			bool wasPaused = pausingSources.Count > 0;
			bool flag;
			do
			{
				flag = false;
				foreach (object pausingSource in pausingSources)
				{
					if (ObjectEx.IsUnityNull(pausingSource))
					{
						if (AI.logIssues)
						{
							RustNavigation.LogError("Removing null pausing source from " + ((Object)baseEntity).name + ".");
						}
						pausingSources.Remove(pausingSource);
						flag = true;
						break;
					}
				}
			}
			while (flag);
			OnChange(wasPaused);
			return pausingSources.Count > 0;
		}
	}

	private ref AgentRow Row
	{
		get
		{
			if (transformSlot < 0)
			{
				return ref shadowRow;
			}
			return ref rows[transformSlot];
		}
	}

	private ref ArrivalState Arrival
	{
		get
		{
			if (transformSlot < 0)
			{
				return ref shadowArrival;
			}
			return ref slotArrivals[transformSlot];
		}
	}

	private ref NavVector3 _nextPositionNS => ref Row.positionNS;

	private ref NavVector3 previousPositionNS => ref Row.previousPositionNS;

	private ref NavVector3 _velocityNS => ref Row.velocityNS;

	private ref float currentSpeed => ref Row.speed.current;

	private ref NavVector3 cachedSteeringForwardNS => ref Row.steeringForwardNS;

	private ref int anchorCheckedTileDataVersion => ref Row.anchorCheckedTileDataVersion;

	private ref uint lastCheckedFlagStamp => ref Row.lastCheckedFlagStamp;

	private ref float _stoppingDistanceOverride => ref Row.stoppingDistanceOverride;

	private bool hasCachedSteeringForward
	{
		get
		{
			return Row.hasSteeringForward != 0;
		}
		set
		{
			Row.hasSteeringForward = AsByte(value);
		}
	}

	private bool followingPath
	{
		get
		{
			return Row.followingPath != 0;
		}
		set
		{
			Row.followingPath = AsByte(value);
		}
	}

	private bool followingCurve
	{
		get
		{
			return Row.followingCurve != 0;
		}
		set
		{
			Row.followingCurve = AsByte(value);
		}
	}

	private bool cornersDirty
	{
		get
		{
			return Row.cornersDirty != 0;
		}
		set
		{
			Row.cornersDirty = AsByte(value);
		}
	}

	private bool lastCornerIsEnd
	{
		get
		{
			return Row.lastCornerIsEnd != 0;
		}
		set
		{
			Row.lastCornerIsEnd = AsByte(value);
		}
	}

	private bool _isStopped
	{
		get
		{
			return Row.isStopped != 0;
		}
		set
		{
			Row.isStopped = AsByte(value);
		}
	}

	public Nullable overrideDirectionWS
	{
		get
		{
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			if (Row.hasOverrideDirection == 0)
			{
				return null;
			}
			return Row.overrideDirectionWS;
		}
		set
		{
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0058: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			ref AgentRow row = ref Row;
			bool num;
			if (!value.HasValue)
			{
				num = row.hasOverrideDirection == 0;
			}
			else
			{
				if (row.hasOverrideDirection == 0)
				{
					goto IL_0043;
				}
				num = row.overrideDirectionWS.Equals(value.Value);
			}
			if (num && !OnNavmeshThatCanMove)
			{
				return;
			}
			goto IL_0043;
			IL_0043:
			row.hasOverrideDirection = AsByte(value.HasValue);
			row.overrideDirectionWS = value.GetValueOrDefault();
			row.facesOverride = 0;
		}
	}

	public float currentDeviation
	{
		get
		{
			return Row.deviation;
		}
		set
		{
			Row.deviation = value;
		}
	}

	private ref NavVector3 arrivalStandNS => ref Arrival.standNS;

	private ref NavVector3 arrivalForwardNS => ref Arrival.forwardNS;

	private ref float arrivalLaneLength => ref Arrival.laneLength;

	private ref float nextCurvePlan => ref Arrival.nextCurvePlan;

	private ref PoseCurve curve => ref Arrival.curve;

	private ref float curveDistance => ref Arrival.curveDistance;

	private ref float curveSpeed => ref Arrival.curveSpeed;

	private ref int curveReplansLeft => ref Arrival.curveReplansLeft;

	private ulong currentPolyRef => Row.polyRef;

	private float agentTypeRadius
	{
		get
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			if (_agentTypeRadius < 0f)
			{
				NavMeshBuildSettings settingsByID = NavMesh.GetSettingsByID(_agentTypeID);
				float agentRadius = settingsByID.agentRadius;
				_agentTypeRadius = ((agentRadius > 0f) ? agentRadius : 0.5f);
			}
			return _agentTypeRadius;
		}
	}

	public bool IsSprinting => currentSpeed >= sprintSpeed;

	private bool IsSteering
	{
		get
		{
			if (!letUnityMoveAgentIfPossible)
			{
				return canSteer;
			}
			return false;
		}
	}

	private NavVector3 SteeringForwardNS
	{
		get
		{
			if (!hasCachedSteeringForward)
			{
				return forward;
			}
			return cachedSteeringForwardNS;
		}
	}

	public bool IsSwimming
	{
		get
		{
			return ((cachedEntity == null) ? baseEntity : cachedEntity).HasFlag(BaseEntity.Flags.Reserved1);
		}
		set
		{
			if (IsSwimming == value)
			{
				return;
			}
			using BaseEntity.FlagsUpdateScope flagsUpdateScope = baseEntity.StartSetFlags(BaseEntity.FlagsUpdateMode.SendNetworkUpdate);
			flagsUpdateScope.Set(BaseEntity.Flags.Reserved1, value);
			RowIsStale();
		}
	}

	private bool HasPendingTransform
	{
		get
		{
			if (transformSlot >= 0)
			{
				return slotPending[transformSlot] != 0;
			}
			return false;
		}
	}

	private static StepFrame FrameNow => new StepFrame
	{
		deltaTime = Time.deltaTime,
		time = tickTime,
		navmeshEpoch = RustNavmesh.ChangeEpoch
	};

	private ushort QueuedSpace
	{
		get
		{
			if (!OnMovingNavmesh)
			{
				return 0;
			}
			return ushort.MaxValue;
		}
	}

	private float4x4 NavToWorldNow
	{
		get
		{
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			if (!OnMovingNavmesh)
			{
				return float4x4.identity;
			}
			return float4x4.op_Implicit(independantNavmesh.NavToWorldMatrix);
		}
	}

	private bool BodyWallsKnown
	{
		get
		{
			if (keepBodyOffWalls && HasLiveEntity && boundNavmesh != null && boundNavmesh.IsValid() && corridor != IntPtr.Zero)
			{
				return RecastWrapper.WallsAroundAvailable;
			}
			return false;
		}
	}

	public NavVector3 WorldToNavSpace(Vector3 positionWS)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (independantNavmesh == null)
		{
			return new NavVector3(positionWS);
		}
		if (HasValidIndependantNavmesh)
		{
			return independantNavmesh.TransformPointFromWorldSpaceToNavSpace(positionWS);
		}
		return new NavVector3(positionWS);
	}

	public Vector3 NavToWorldSpace(NavVector3 positionNS)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		if (independantNavmesh == null)
		{
			return positionNS.Value;
		}
		if (HasValidIndependantNavmesh)
		{
			return independantNavmesh.TransformPointFromNavSpaceToWorldSpace(positionNS);
		}
		return positionNS.Value;
	}

	public Vector3 NavToWorldDirection(NavVector3 directionNS)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		if (independantNavmesh == null)
		{
			return directionNS.Value;
		}
		if (HasValidIndependantNavmesh)
		{
			return independantNavmesh.TransformDirectionFromNavSpaceToWorldSpace(directionNS);
		}
		return directionNS.Value;
	}

	public NavVector3 WorldToNavDirection(Vector3 directionWS)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (independantNavmesh == null)
		{
			return new NavVector3(directionWS);
		}
		if (HasValidIndependantNavmesh)
		{
			return independantNavmesh.TransformDirectionFromWorldSpaceToNavSpace(directionWS);
		}
		return new NavVector3(directionWS);
	}

	private bool SamplePositionInternal(NavVector3 positionNS, out NavHit hitNS, float maxDistance, out ulong nearestPolyRef, bool includeGatedDoorPolys = false)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RustNavMeshAgent.SamplePositionInternal"))
		{
			hitNS = default;
			nearestPolyRef = 0uL;
			if (boundNavmesh != null)
			{
				return boundNavmesh.SamplePositionPoly(positionNS, out hitNS, maxDistance * Vector3.one, out nearestPolyRef, includeGatedDoorPolys, npcDoorsWillOpen);
			}
			return false;
		}
	}

	public bool SamplePosition(Vector3 positionWS, out NavMeshHit hitWS, float maxDistance, bool debugDraw = true)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		hitWS = default;
		if (!SamplePosition(WorldToNavSpace(positionWS), out var hitNS, maxDistance, debugDraw))
		{
			return false;
		}
		hitWS = hitNS.ToUnity();
		hitWS.position = NavToWorldSpace(hitNS.position);
		hitWS.normal = NavToWorldDirection(hitNS.normal);
		return true;
	}

	public bool SamplePosition(NavVector3 positionNS, out NavHit hitNS, float maxDistance, bool debugDraw = true)
	{
		ulong nearestPolyRef;
		return SamplePositionPoly(positionNS, out hitNS, maxDistance, out nearestPolyRef, debugDraw);
	}

	public bool SamplePositionPoly(NavVector3 positionNS, out NavHit hitNS, float maxDistance, out ulong nearestPolyRef, bool debugDraw = true, bool includeGatedDoorPolys = false)
	{
		using (TimeWarning.New("RustNavMeshAgent.SamplePosition"))
		{
			bool flag = SamplePositionInternal(positionNS, out hitNS, maxDistance, out nearestPolyRef, includeGatedDoorPolys);
			float num = 1f;
			if (flag && maxDistance > num && Mathf.Abs(hitNS.position.y - positionNS.y) > num && SampleGroundPositionWithPhysics(positionNS, out var hitInfoNS, 3.5f) && SamplePositionInternal(hitInfoNS.point, out var hitNS2, num, out var nearestPolyRef2, includeGatedDoorPolys))
			{
				nearestPolyRef = nearestPolyRef2;
				hitNS = hitNS2;
			}
			if (!flag)
			{
				return false;
			}
			return true;
		}
	}

	public bool Raycast(NavVector3 startNS, NavVector3 endNS, out NavHit hitNS)
	{
		ulong startRef = 0uL;
		return Raycast(ref startRef, startNS, endNS, out hitNS);
	}

	private bool Raycast(ref ulong startRef, NavVector3 startNS, NavVector3 endNS, out NavHit hitNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.Raycast"))
		{
			hitNS = default;
			if (boundNavmesh == null)
			{
				if (AI.logIssues)
				{
					BaseEntity baseEntity = base.baseEntity;
					RustNavigation.LogError(string.Format("No navmesh bound, cannot raycast for {0} from {1} to {2}", ((baseEntity != null) ? ((Object)baseEntity).name : null) ?? "unknown entity", startNS, endNS));
				}
				return false;
			}
			return boundNavmesh.Raycast(ref startRef, startNS, endNS, out hitNS, npcDoorsWillOpen);
		}
	}

	public bool CalculatePath(NavVector3 startNS, NavVector3 endNS, RustNavMeshPath pathNS)
	{
		ulong startRef = 0uL;
		return CalculatePath(ref startRef, startNS, endNS, pathNS);
	}

	private bool CalculatePath(ref ulong startRef, NavVector3 startNS, NavVector3 endNS, RustNavMeshPath pathNS)
	{
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RustNavMeshAgent.CalculatePath"))
		{
			pathNS.Reset();
			bool flag = false;
			if (boundNavmesh != null)
			{
				flag = boundNavmesh.CalculatePath(ref startRef, startNS, endNS, pathNS, npcDoorsWillOpen);
			}
			else
			{
				flag = false;
				if (AI.logIssues)
				{
					BaseEntity baseEntity = base.baseEntity;
					RustNavigation.LogError(string.Format("No navmesh bound, cannot calculate path for {0} from {1} to {2}", ((baseEntity != null) ? ((Object)baseEntity).name : null) ?? "unknown entity", startNS, endNS));
				}
			}
			if (flag)
			{
				_ = pathNS.status;
			}
			return flag;
		}
	}

	private bool SampleReachTarget(NavVector3 locationNS, out NavHit hitNS)
	{
		if (!SamplePosition(locationNS, out hitNS, 2f))
		{
			return false;
		}
		float num = ((locationNS.y - hitNS.position.y > 0.75f) ? 0.35f : 1f);
		return NavVector3.DistanceXZ(hitNS.position, locationNS) <= num;
	}

	public bool CanReach(Vector3 locationWS, bool updateLastValidPath = false)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return CanReach(WorldToNavSpace(locationWS), updateLastValidPath);
	}

	public bool CanReach(NavVector3 locationNS, bool updateLastValidPath = false)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Invalid comparison between Unknown and I4
		using (TimeWarning.New("RustNavMeshAgent.CanReach"))
		{
			if (!SampleReachTarget(locationNS, out var hitNS))
			{
				return false;
			}
			if (!CalculatePath(hitNS.position, tempPath))
			{
				return false;
			}
			bool result = (int)tempPath.status == 0;
			if (updateLastValidPath)
			{
				lastValidPath.Clear();
				lastValidPath.AddRange(tempPath.corners);
			}
			return result;
		}
	}

	public bool HasStraightPathTo(Vector3 locationWS)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return HasStraightPathTo(WorldToNavSpace(locationWS));
	}

	public bool HasStraightPathTo(NavVector3 locationNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.HasStraightPathTo"))
		{
			if (!SampleReachTarget(locationNS, out var hitNS))
			{
				return false;
			}
			NavHit hitNS2;
			return !Raycast(hitNS.position, out hitNS2) || NavVector3.DistanceXZ(hitNS2.position, hitNS.position) <= 0.01f;
		}
	}

	public bool SetDestinationWithParams(Vector3 targetPositionWS, bool autoBraking = true, Speeds? gait = null, float? acceleration = null, float? deceleration = null, float? deviation = null, float? swimDepth = null, float? stoppingDistance = null)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return SetDestinationWithParams(WorldToNavSpace(targetPositionWS), autoBraking, gait, acceleration, deceleration, deviation, swimDepth, stoppingDistance);
	}

	public bool SetDestinationWithParams(NavVector3 targetPositionNS, bool autoBraking = true, Speeds? gait = null, float? acceleration = null, float? deceleration = null, float? deviation = null, float? swimDepth = null, float? stoppingDistance = null)
	{
		if (!SetDestination(targetPositionNS))
		{
			return false;
		}
		this.autoBraking = autoBraking;
		SetStoppingDistanceOverride(stoppingDistance ?? (-1f));
		if (gait.HasValue)
		{
			SetGait(gait.Value);
		}
		if (acceleration.HasValue)
		{
			this.acceleration = acceleration.Value;
		}
		if (deceleration.HasValue)
		{
			this.deceleration.Value = deceleration.Value;
		}
		if (deviation.HasValue)
		{
			currentDeviation = deviation.Value;
		}
		if (swimDepth.HasValue)
		{
			desiredSwimDepth.Value = swimDepth.Value;
		}
		return true;
	}

	private void OnEnable()
	{
		enabledComponents.TryAdd(this);
		inEnabledSet = true;
		JoinMovementTransforms();
		cachedEntity = baseEntity;
		isScientist = BaseNetworkableEx.Is<ScientistNPC2>((Object)(object)baseEntity, out ScientistNPC2 _);
		npcDoorsOpenForEntity = baseEntity.IsNpcPlayer();
		((Component)this).TryGetComponent<SenseComponent>(ref senses);
		RowIsStale();
		if (corridor == IntPtr.Zero)
		{
			corridor = RecastWrapper.CreateCorridor();
		}
		_acceleration.SetOwner(this);
		deceleration.SetOwner(this);
		desiredSwimDepth.SetOwner(this);
		Row.speed.acceleration = _acceleration.Value;
		Row.speed.deceleration = deceleration.Value;
		TryBindNavmesh();
		previousPositionNS = _nextPositionNS;
		TrySyncWorldPosWithNavPos();
	}

	internal void TryBindNavmesh()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		BindNavmeshAt(AgentTransform.position);
		_nextPositionNS = WorldToNavSpace(AgentTransform.position);
		if (SamplePositionPoly(_nextPositionNS, out var hitNS, 10f, out var nearestPolyRef, debugDraw: true, includeGatedDoorPolys: true))
		{
			_nextPositionNS = hitNS.position;
		}
		AnchorCorridor(nearestPolyRef, _nextPositionNS);
		previousPositionNS = _nextPositionNS;
	}

	private void BindNavmeshAt(Vector3 positionWS)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		Row.checkedEpoch = -1;
		lastCheckedFlagStamp = 0u;
		anchorCheckedTileDataVersion = -1;
		RowIsStale();
		ForgetBodyWalls();
		independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(positionWS);
		if (HasValidIndependantNavmesh)
		{
			boundNavmesh = independantNavmesh.Navmesh;
		}
		else
		{
			boundNavmesh = (RustNavigation.Instance.IsDefaultNavmeshBuilt() ? RustNavigation.Instance.DefaultNavmesh : null);
		}
	}

	private void OnDestroy()
	{
		if (corridor != IntPtr.Zero)
		{
			RecastWrapper.FreeCorridor(corridor);
			corridor = IntPtr.Zero;
			RefreshPolyRef();
		}
	}

	private void OnDisable()
	{
		inEnabledSet = false;
		enabledComponents.Remove(this);
		try
		{
			LeaveMovementTransforms();
		}
		finally
		{
			if (enabledComponents.Count == 0 && !transformBatchActive)
			{
				DisposeTransformBatch();
			}
			ResetPath();
		}
	}

	public static void RebindAgentsAfterNavmeshSwap()
	{
		int count = enabledComponents.Count;
		for (int i = 0; i < count; i++)
		{
			RustNavMeshAgent rustNavMeshAgent = enabledComponents[i];
			if (!ObjectEx.IsUnityNull(rustNavMeshAgent) && (rustNavMeshAgent.boundNavmesh == null || !rustNavMeshAgent.boundNavmesh.IsValid()))
			{
				rustNavMeshAgent.TryBindNavmesh();
				rustNavMeshAgent.ResetPath();
			}
		}
	}

	public static void TickEnabledComponents()
	{
		float deltaTime = Time.deltaTime;
		tickTime = Time.time;
		bool flag = seenNavmeshHandleEpoch != RustNavmesh.HandleEpoch;
		seenNavmeshHandleEpoch = RustNavmesh.HandleEpoch;
		if (seenTileDataEpoch != RustNavmesh.TileDataEpoch)
		{
			seenTileDataEpoch = RustNavmesh.TileDataEpoch;
			for (int i = 0; i < residentCount; i++)
			{
				rows[i].settled = 0;
			}
		}
		bool ticksFromRows = TicksFromRows;
		int num = residentCount;
		transformBatchActive = true;
		try
		{
			for (int j = 0; j < num && j < residentCount; j++)
			{
				ref AgentRow reference = ref rows[j];
				if (ticksFromRows && IsSettled(in reference))
				{
					if (StillTurnsToFace(in reference) && slotPending[j] == 0)
					{
						QueueTurnToFace(ref reference, j, 2);
					}
				}
				else if (ticksFromRows && !flag && FollowsFromRow(in reference) && slotPending[j] == 0 && !WaterSampleIsDue(in reference, in slotSwims[j]))
				{
					QueueStepFromRow(ref reference, deltaTime);
					reference.faceInStep = AsByte(reference.hasOverrideDirection != 0 && (reference.stepFlags & 2) != 0);
					reference.previousPositionNS = reference.positionNS;
					MarkStepQueued(j, 2);
				}
				else
				{
					RustNavMeshAgent rustNavMeshAgent = residentAgents[j];
					if (rustNavMeshAgent.HasLiveEntity)
					{
						rustNavMeshAgent.Tick(deltaTime);
					}
				}
			}
		}
		finally
		{
			try
			{
				FlushTransformBatch();
			}
			finally
			{
				transformBatchActive = false;
				if (enabledComponents.Count == 0)
				{
					DisposeTransformBatch();
				}
			}
		}
	}

	private void Tick(float deltaTime)
	{
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		Nullable pendingRotation = null;
		bool flag = false;
		ref AgentRow row = ref Row;
		try
		{
			using (TimeWarning.New("RustNavMeshAgent.Tick"))
			{
				bool flag2 = row.eyesLead != 0;
				if (flag2 && !OnNavmeshThatCanMove && !senses.HasTarget)
				{
					row.eyesLead = 0;
				}
				if (updateRotation && row.hasOverrideDirection != 0)
				{
					row.hasSteeringForward = 0;
					row.angularSpeed = _angularSpeed;
					flag = true;
				}
				else if (updateRotation & flag2)
				{
					using (TimeWarning.New("Tick.Rotation"))
					{
						row.hasSteeringForward = 0;
						DropTurnRound();
						Matrix4x4 eyeTransform = senses.GetEyeTransform();
						pendingRotation = Quaternion.LookRotation(Vector3Ex.NormalizeXZ(eyeTransform.rotation * Vector3.forward));
					}
				}
				if (row.followingCurve != 0 && !IsPaused && row.isStopped == 0)
				{
					TickCurve(deltaTime);
					return;
				}
				bool flag3 = row.followingPath != 0 || row.followingCurve != 0;
				if (!flag3 || IsPaused || row.isStopped != 0)
				{
					if (!flag3)
					{
						EnsureAnchorValidAfterTileRebuild();
					}
					row.velocityNS = ((row.positionNS == row.previousPositionNS) ? NavVector3.zero : ((row.positionNS - row.previousPositionNS).Flat() / deltaTime));
					if (row.speed.current != 0f || row.previousPositionNS != row.positionNS)
					{
						using (TimeWarning.New("Tick.NoPath"))
						{
							row.speed.current = Mathf.SmoothDamp(row.speed.current, (row.positionNS - row.previousPositionNS).magnitude / deltaTime, ref row.dampVelocity, 1f, 9999f, deltaTime * 10f);
							if (row.speed.current < 0.005f)
							{
								row.speed.current = 0f;
							}
							return;
						}
					}
					if (!flag3 && !pendingRotation.HasValue && ((row.eyesLead == 0) | flag))
					{
						row.angularSpeed = _angularSpeed;
						row.updatesRotation = AsByte(_updateRotation);
						row.settled = AsByte(boundNavmesh == null || row.anchorCheckedTileDataVersion == boundNavmesh.TileDataVersion);
					}
					return;
				}
				bool isSteering = IsSteering;
				float stopping = RestingDistance(currentStoppingDistance);
				if (boundNavmesh == null || corridor == IntPtr.Zero)
				{
					ResetPath();
					return;
				}
				if (!boundNavmesh.IsValid())
				{
					ResetPath();
					TryBindNavmesh();
					return;
				}
				if (HasPendingTransform)
				{
					LandOwnUpdate();
					if (!hasPath)
					{
						return;
					}
				}
				if (steppedOffCorridor)
				{
					steppedOffCorridor = false;
					if (repairCorridorTrails && !PlanCrosses(currentPolyRef) && !TryStitchCorridor())
					{
						TryReplanFromHere();
					}
				}
				if (row.lastArrival != 1)
				{
					QueuePathFollowing(stopping, isSteering, deltaTime, decideInStep: true, 0f, flag, ref pendingRotation);
					return;
				}
				row.navmesh = boundNavmesh.NavMeshHandle;
				row.corridor = corridor;
				row.speed.stopping = stopping;
				NoteNpcDoors(ref row);
				if (!CorridorStillHolds(ref row, RustNavmesh.ChangeEpoch, npcDoorsWillOpen) && !ReplanAfterCorridorBroke())
				{
					return;
				}
				PullCornersIfNeeded(ref row, isSteering, tickTime);
				if (row.cornerCount == 0)
				{
					ResetPath();
					return;
				}
				float remaining = RemainingAlongCorners(in row);
				if (ApplyArrival(ref remaining))
				{
					if (PathEnds(in row, remaining))
					{
						ResetPath();
					}
					else
					{
						QueuePathFollowing(stopping, isSteering, deltaTime, decideInStep: false, remaining, flag, ref pendingRotation);
					}
				}
			}
		}
		finally
		{
			row.previousPositionNS = row.positionNS;
			if (pendingRotation.HasValue)
			{
				QueueRotationOverride(pendingRotation.Value);
			}
			else if (flag && transformSlot >= 0)
			{
				if (slotPending[transformSlot] != 0)
				{
					row.faceInStep = 1;
				}
				else
				{
					QueueTurnToFace(ref row, transformSlot, 1);
				}
			}
		}
	}

	public void SetStoppingDistanceOverride(float distance)
	{
		SetStepSetting(ref _stoppingDistanceOverride, distance);
	}

	public bool FindClosestEdge(out NavHit hitNS)
	{
		hitNS = default;
		if (boundNavmesh != null)
		{
			ulong startRef = currentPolyRef;
			return boundNavmesh.FindDistanceToWall(ref startRef, _nextPositionNS, 10f, out hitNS, npcDoorsWillOpen);
		}
		return false;
	}

	public bool FindClosestEdge(NavVector3 positionNS, out NavHit hitNS)
	{
		hitNS = default;
		ulong startRef = 0uL;
		if (boundNavmesh != null)
		{
			return boundNavmesh.FindDistanceToWall(ref startRef, positionNS, 10f, out hitNS, npcDoorsWillOpen);
		}
		return false;
	}

	public bool SampleConnectedPositions(float maxRadius, float minRadius, int count, List<NavVector3> resultsNS, float angleOffset = -1f)
	{
		if (boundNavmesh == null)
		{
			return false;
		}
		if (angleOffset < 0f)
		{
			angleOffset = Rng.Range(0f, MathF.PI * 2f);
		}
		ulong startRef = currentPolyRef;
		return boundNavmesh.FindDonutPointsInCircle(ref startRef, _nextPositionNS, maxRadius, minRadius, angleOffset, count, resultsNS, npcDoorsWillOpen);
	}

	public bool SampleConnectedPositions(NavVector3 centerNS, float maxRadius, float minRadius, int count, List<NavVector3> resultsNS, float angleOffset = -1f)
	{
		if (boundNavmesh == null)
		{
			return false;
		}
		if (angleOffset < 0f)
		{
			angleOffset = Rng.Range(0f, MathF.PI * 2f);
		}
		ulong startRef = 0uL;
		if (currentPolyRef != 0L && NavVector3.Distance(centerNS, _nextPositionNS) <= maxRadius)
		{
			startRef = currentPolyRef;
		}
		return boundNavmesh.FindDonutPointsInCircle(ref startRef, centerNS, maxRadius, minRadius, angleOffset, count, resultsNS, npcDoorsWillOpen);
	}

	public bool FindFloor(ulong startRef, float maxArea, ulong[] refs, out int count, uint[] tiles, out int tileCount, out float area, out Vector3 centreWS, out float radius, out bool open, out uint stamp)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		count = 0;
		tileCount = 0;
		area = 0f;
		centreWS = default;
		radius = 0f;
		open = false;
		stamp = 0u;
		if (boundNavmesh == null)
		{
			return false;
		}
		ulong startRef2 = startRef;
		if (!boundNavmesh.FindFloor(ref startRef2, _nextPositionNS, maxArea, refs, out count, tiles, out tileCount, out area, out var boundsMinNS, out var boundsMaxNS, out open, out stamp, npcDoorsWillOpen))
		{
			return false;
		}
		centreWS = NavToWorldSpace((boundsMinNS + boundsMaxNS) * 0.5f);
		radius = NavVector3.Distance(boundsMinNS, boundsMaxNS) * 0.5f;
		return true;
	}

	public ulong WalkablePolyRef()
	{
		if (!SamplePositionPoly(_nextPositionNS, out var _, 2.5f, out var nearestPolyRef, debugDraw: false))
		{
			return 0uL;
		}
		return nearestPolyRef;
	}

	public bool FloorUnchangedSince(uint[] tiles, int count, uint stamp)
	{
		if (boundNavmesh != null)
		{
			return boundNavmesh.TileStampsUnchangedSince(tiles, count, stamp);
		}
		return false;
	}

	public void FloorBorder(ulong[] refs, int count, List<Vector3> segmentsWS)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		if (boundNavmesh == null)
		{
			return;
		}
		PooledList<NavVector3> val = Pool.Get<PooledList<NavVector3>>();
		try
		{
			boundNavmesh.FloorBorder(refs, count, (List<NavVector3>)(object)val, npcDoorsWillOpen);
			foreach (NavVector3 item in (List<NavVector3>)(object)val)
			{
				segmentsWS.Add(NavToWorldSpace(item));
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public bool SetDestination(Vector3 targetPositionWS)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return SetDestination(WorldToNavSpace(targetPositionWS));
	}

	public bool SetDestination(NavVector3 targetPositionNS)
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RustNavMeshAgent.SetDestination"))
		{
			StopArrival();
			if (hasPath && CurPathNS.GetDestinationNS() == targetPositionNS)
			{
				return true;
			}
			if (TryPatchMovingDestination(targetPositionNS))
			{
				return true;
			}
			if (!CalculatePath(targetPositionNS, tempPath) || (int)tempPath.status != 0)
			{
				return false;
			}
			if (!SetPath(tempPath))
			{
				return false;
			}
			return true;
		}
	}

	private bool TryPatchMovingDestination(NavVector3 targetPositionNS)
	{
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		if (corridor == IntPtr.Zero || boundNavmesh == null)
		{
			return false;
		}
		if (Time.time - lastFullPlanTime >= 1f)
		{
			return false;
		}
		bool flag = followingPath;
		if (flag)
		{
			if ((int)CurPathNS.status != 0 || CurPathNS.corners.Count == 0)
			{
				return false;
			}
			if (NavVector3.Distance(CurPathNS.GetDestinationNS(), targetPositionNS) > 3f)
			{
				return false;
			}
		}
		else
		{
			ulong num = currentPolyRef;
			if (num == 0L)
			{
				return false;
			}
			if (NavVector3.Distance(_nextPositionNS, targetPositionNS) > 3f)
			{
				return false;
			}
			AnchorCorridor(num, _nextPositionNS);
		}
		bool flag2 = boundNavmesh.CorridorMoveTargetPosition(corridor, targetPositionNS, out var resultTargetNS, npcDoorsWillOpen);
		RefreshPolyRef();
		if (!flag2)
		{
			return false;
		}
		NavVector3 navVector = resultTargetNS - targetPositionNS;
		if (Mathf.Abs(navVector.x) > 0.5f || Mathf.Abs(navVector.y) > 2f || Mathf.Abs(navVector.z) > 0.5f)
		{
			return false;
		}
		if (flag)
		{
			CurPathNS.corners[CurPathNS.corners.Count - 1] = resultTargetNS;
		}
		else
		{
			CurPathNS.corners.Clear();
			CurPathNS.corners.Add(_nextPositionNS);
			CurPathNS.corners.Add(resultTargetNS);
			CurPathNS.polyRefCount = 0;
			CurPathNS.status = (NavMeshPathStatus)0;
		}
		StartFollowing();
		return true;
	}

	private void StartFollowing()
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		ref AgentRow row = ref Row;
		if (row.followingPath == 0 || row.isStopped != 0)
		{
			row.stepsFromRow = 0;
		}
		row.settled = 0;
		row.followingPath = 1;
		row.cornersDirty = 1;
		row.isStopped = 0;
		row.destination = CurPathNS.GetDestinationNS().Value;
	}

	public bool SetPath(RustNavMeshPath pathNS)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Invalid comparison between Unknown and I4
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RustNavMeshAgent.SetPath"))
		{
			if ((int)pathNS.status == 2)
			{
				ResetPath();
				return false;
			}
			if (pathNS.polyRefCount == 0 || pathNS.polyRefs[0] != currentPolyRef)
			{
				ulong startRef = currentPolyRef;
				if (boundNavmesh == null || !boundNavmesh.CalculatePath(ref startRef, _nextPositionNS, pathNS.GetDestinationNS(), scratchPath, npcDoorsWillOpen) || (int)scratchPath.status != 0)
				{
					ResetPath();
					return false;
				}
				pathNS = scratchPath;
			}
			CurPathNS.CopyFrom(pathNS);
			IntPtr intPtr = corridor;
			ulong[] polyRefs = CurPathNS.polyRefs;
			int polyRefCount = CurPathNS.polyRefCount;
			NavVector3 destinationNS = CurPathNS.GetDestinationNS();
			RecastWrapper.CorridorSetPath(intPtr, polyRefs, polyRefCount, in destinationNS.Value);
			RefreshPolyRef();
			steppedOffCorridor = false;
			StartFollowing();
			lastFullPlanTime = Time.time;
			lastValidPath.Clear();
			lastValidPath.AddRange(CurPathNS.corners);
			return true;
		}
	}

	private void AnchorCorridor(ulong polyRef, NavVector3 positionNS)
	{
		if (corridor != IntPtr.Zero)
		{
			RecastWrapper.CorridorReset(corridor, polyRef, in positionNS.Value);
		}
		RefreshPolyRef();
		steppedOffCorridor = false;
	}

	public void Move(NavVector3 deltaNS)
	{
		DropTurnRound();
		if (!QueueDeltaMove(deltaNS))
		{
			MoveInternal(deltaNS, null);
		}
	}

	private bool TurnsWithMove(NavVector3 flatOffsetNS)
	{
		if (_updateRotation && !IsPaused && !overrideDirectionWS.HasValue)
		{
			return flatOffsetNS.Value.sqrMagnitude > 1E-06f;
		}
		return false;
	}

	private void MoveInternal(NavVector3 deltaNS, float? remainingDistanceHint)
	{
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RustNavMeshAgent.Move"))
		{
			if (!letUnityMoveAgentIfPossible && canSteer && !IsPaused)
			{
				deltaNS = AdjustMovementForSteering(deltaNS, remainingDistanceHint);
			}
			if (boundNavmesh == null || !boundNavmesh.IsValid())
			{
				TryBindNavmesh();
			}
			if (boundNavmesh != null && corridor != IntPtr.Zero)
			{
				if (HasStaleAnchor)
				{
					TryBindNavmesh();
					ResetPath();
					return;
				}
				bool flag = boundNavmesh.CorridorMove(corridor, _nextPositionNS + deltaNS, out var resultPos, out var _, npcDoorsWillOpen);
				RefreshPolyRef();
				if (flag)
				{
					_nextPositionNS = resultPos;
				}
				else if (followingPath)
				{
					ResetPath();
				}
			}
			Nullable newRotation = null;
			bool flag2 = false;
			NavVector3 navVector = deltaNS.Flat();
			if (TurnsWithMove(navVector))
			{
				using (TimeWarning.New("Move.RotationWrite"))
				{
					Vector3 val = NavToWorldDirection(navVector);
					if (!letUnityMoveAgentIfPossible && canSteer)
					{
						newRotation = Quaternion.LookRotation(val);
						cachedSteeringForwardNS = navVector.NormalizeXZ();
						hasCachedSteeringForward = true;
					}
					else
					{
						newRotation = Quaternion.LookRotation(val);
						flag2 = true;
						hasCachedSteeringForward = false;
					}
				}
			}
			else
			{
				hasCachedSteeringForward = false;
			}
			if (flag2)
			{
				newRotation = Quaternion.RotateTowards(AgentTransform.rotation, newRotation.Value, _angularSpeed * Time.deltaTime);
			}
			SyncWorldPosWithNavPos(newRotation);
			TryOpenDoors();
		}
	}

	private Vector3 GetMovementWorldPosition()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		if (!canSwim)
		{
			return NavToWorldSpace(_nextPositionNS + NavVector3.up * _baseOffset);
		}
		return CalculateSwimmingWorldPosition();
	}

	private bool TrySyncWorldPosWithNavPos()
	{
		return SyncWorldPosWithNavPos(null);
	}

	private bool SyncWorldPosWithNavPos(Nullable newRotation)
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RustNavMeshAgent.TrySyncWorldPosWithNavPos"))
		{
			LandOwnUpdate();
			if (!_updatePosition)
			{
				if (newRotation.HasValue)
				{
					AgentTransform.rotation = newRotation.Value;
				}
			}
			else if (newRotation.HasValue)
			{
				AgentTransform.SetPositionAndRotation(GetMovementWorldPosition(), newRotation.Value);
			}
			else
			{
				AgentTransform.position = GetMovementWorldPosition();
			}
			return _updatePosition;
		}
	}

	public bool Warp(Vector3 newPositionWS)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		return WarpToWorldPosition(newPositionWS);
	}

	public bool Warp(NavVector3 newPositionNS)
	{
		using (TimeWarning.New("RustNavMeshAgent.Warp"))
		{
			LandOwnUpdate();
			if (!SamplePositionPoly(newPositionNS, out var hitNS, 1f, out var nearestPolyRef))
			{
				return false;
			}
			_nextPositionNS = hitNS.position;
			previousPositionNS = _nextPositionNS;
			ForgetBodyWalls();
			AnchorCorridor(nearestPolyRef, _nextPositionNS);
			ResetPath();
			TrySyncWorldPosWithNavPos();
			return true;
		}
	}

	public bool WarpToWorldPosition(Vector3 newPositionWS)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		LandOwnUpdate();
		BindNavmeshAt(newPositionWS);
		return Warp(WorldToNavSpace(newPositionWS));
	}

	private void EnsureAnchorValid()
	{
		if (corridor == IntPtr.Zero)
		{
			return;
		}
		if (boundNavmesh == null || !boundNavmesh.IsValid())
		{
			TryBindNavmesh();
			return;
		}
		ulong num = currentPolyRef;
		if (num == 0L || !boundNavmesh.IsValidPolyRef(num))
		{
			if (SamplePositionPoly(_nextPositionNS, out var hitNS, 2.5f, out var nearestPolyRef, debugDraw: false, includeGatedDoorPolys: true) && nearestPolyRef != 0L)
			{
				_nextPositionNS = hitNS.position;
				AnchorCorridor(nearestPolyRef, _nextPositionNS);
				previousPositionNS = _nextPositionNS;
				ResetPath();
			}
			else
			{
				TryBindNavmesh();
				ResetPath();
			}
			if (currentPolyRef != 0L && !IsPaused)
			{
				TrySyncWorldPosWithNavPos();
			}
		}
	}

	private void EnsureAnchorValidAfterTileRebuild()
	{
		if (boundNavmesh != null && anchorCheckedTileDataVersion != boundNavmesh.TileDataVersion && !IsPaused)
		{
			anchorCheckedTileDataVersion = boundNavmesh.TileDataVersion;
			if (currentPolyRef != 0L)
			{
				EnsureAnchorValid();
			}
		}
	}

	public bool CalculatePath(Vector3 targetPositionWS, RustNavMeshPath pathNS)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return CalculatePath(WorldToNavSpace(targetPositionWS), pathNS);
	}

	public bool CalculatePath(NavVector3 targetPositionNS, RustNavMeshPath pathNS)
	{
		EnsureAnchorValid();
		ulong startRef = currentPolyRef;
		return CalculatePath(ref startRef, _nextPositionNS, targetPositionNS, pathNS);
	}

	public bool Raycast(Vector3 targetPositionWS, out NavMeshHit hitWS)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		hitWS = default;
		if (!Raycast(WorldToNavSpace(targetPositionWS), out var hitNS))
		{
			return false;
		}
		hitWS = hitNS.ToUnity();
		hitWS.position = NavToWorldSpace(hitNS.position);
		hitWS.normal = NavToWorldDirection(hitNS.normal);
		return true;
	}

	public bool Raycast(NavVector3 targetPositionNS, out NavHit hitNS)
	{
		ulong startRef = currentPolyRef;
		return Raycast(ref startRef, _nextPositionNS, targetPositionNS, out hitNS);
	}

	public bool IsPositionOnNavmesh(Vector3 positionWS, out NavMeshHit hitWS)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		hitWS = default;
		if (!IsPositionOnNavmesh(WorldToNavSpace(positionWS), out var hitNS))
		{
			return false;
		}
		hitWS = hitNS.ToUnity();
		hitWS.position = NavToWorldSpace(hitNS.position);
		hitWS.normal = NavToWorldDirection(hitNS.normal);
		return true;
	}

	public bool IsPositionOnNavmesh(NavVector3 positionNS, out NavHit hitNS, float maxDistance = 2f)
	{
		return SamplePosition(positionNS, out hitNS, maxDistance);
	}

	public void ResetPath()
	{
		using (TimeWarning.New("RustNavMeshAgent.ResetPath"))
		{
			LandOwnUpdate();
			StopArrival();
			CurPathNS.Reset();
			followingPath = false;
			Row.cornerCount = 0;
			cornersDirty = true;
			lastCornerIsEnd = false;
			AnchorCorridor(currentPolyRef, _nextPositionNS);
			autoBraking = true;
			_desiredSpeed = 0f;
			RowIsStale();
			if (!letUnityMoveAgentIfPossible)
			{
				_acceleration.Reset();
				deceleration.Reset();
			}
			currentDeviation = 0f;
			_stoppingDistanceOverride = -1f;
			DropTurnRound();
		}
	}

	public bool TryGetArrival(out Vector3 standWS, out Vector3 facingWS)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		standWS = (hasArrival ? NavToWorldSpace(arrivalStandNS) : default(Vector3));
		facingWS = (hasArrival ? NavToWorldDirection(arrivalForwardNS) : default(Vector3));
		return hasArrival;
	}

	public float ClearLaneBehind(Vector3 standWS, Vector3 facingWS, float maxLength)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		NavVector3 navVector = WorldToNavSpace(standWS);
		NavVector3 navVector2 = WorldToNavDirection(-facingWS).NormalizeXZ();
		if (!Raycast(navVector, navVector + navVector2 * maxLength, out var hitNS))
		{
			if (!float.IsNaN(hitNS.position.x))
			{
				return maxLength;
			}
			return 0f;
		}
		return NavVector3.DistanceXZ(navVector, hitNS.position);
	}

	public bool IsDockedAt(Vector3 standWS, Vector3 facingWS)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		return IsDockedAt(WorldToNavSpace(standWS), WorldToNavDirection(facingWS).NormalizeXZ());
	}

	public bool SetDestinationFacing(Vector3 standWS, Vector3 facingWS, float laneLength, Speeds? gait = null)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		NavVector3 navVector = WorldToNavSpace(standWS);
		NavVector3 navVector2 = WorldToNavDirection(facingWS).NormalizeXZ();
		if (!CanArriveFacing)
		{
			return SetDestinationWithParams(navVector, autoBraking: true, gait);
		}
		if (hasArrival && NavVector3.DistanceXZ(navVector, arrivalStandNS) < 0.05f && NavVector3.Dot(navVector2, arrivalForwardNS) > 0.999f)
		{
			return true;
		}
		if (IsDockedAt(navVector, navVector2))
		{
			ResetPath();
			LastArrival = ArrivalOutcome.Docked;
			return true;
		}
		ResetPath();
		arrivalStandNS = navVector;
		arrivalForwardNS = navVector2;
		arrivalLaneLength = Mathf.Max(0f, laneLength);
		curveReplansLeft = 2;
		if (IsWithinCurvePlanningRange() && TryPlanCurve(allowTurnOnTheSpot: true, out var best))
		{
			BeginCurve(in best);
			return true;
		}
		NavVector3 targetPositionNS = navVector - navVector2 * arrivalLaneLength;
		float? deviation = 0f;
		if (!SetDestinationWithParams(targetPositionNS, autoBraking: true, gait, null, null, deviation))
		{
			LastArrival = ArrivalOutcome.Aborted;
			return false;
		}
		nextCurvePlan = 0f;
		LastArrival = ArrivalOutcome.Docking;
		return true;
	}

	private void StopArrival()
	{
		followingCurve = false;
		if (hasArrival)
		{
			LastArrival = ArrivalOutcome.Aborted;
		}
	}

	private bool IsDockedAt(NavVector3 standNS, NavVector3 forwardNS)
	{
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		NavVector3 navVector = (standNS - _nextPositionNS).Flat();
		float num = NavVector3.Dot(navVector, forwardNS);
		float magnitude = (navVector - forwardNS * num).magnitude;
		if (Mathf.Abs(num) <= 0.3f && magnitude <= 0.3f)
		{
			return Vector3.Angle(Heading.Value, forwardNS.Value) <= 25f;
		}
		return false;
	}

	private bool IsWithinCurvePlanningRange()
	{
		return NavVector3.DistanceXZ(_nextPositionNS, arrivalStandNS) <= arrivalLaneLength + 5f;
	}

	private bool ApplyArrival(ref float remaining)
	{
		bool flag = lastCornerIsEnd && remaining <= RestingDistance(currentStoppingDistance) + 0.5f;
		if ((flag || Time.time >= nextCurvePlan) && IsWithinCurvePlanningRange())
		{
			nextCurvePlan = Time.time + 0.25f;
			if (TryPlanCurve(flag, out var best))
			{
				BeginCurve(in best);
				return false;
			}
		}
		if (flag)
		{
			ResetPath();
			return false;
		}
		remaining += arrivalLaneLength;
		return true;
	}

	private bool TryPlanCurve(bool allowTurnOnTheSpot, out PoseCurve best)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		best = default;
		Vector2 val = new Vector2(_nextPositionNS.x, _nextPositionNS.z);
		float num = PoseCurve.HeadingOf(new Vector2(Heading.x, Heading.z));
		Vector2 val2 = new Vector2(arrivalStandNS.x, arrivalStandNS.z);
		Vector2 val3 = new Vector2(arrivalForwardNS.x, arrivalForwardNS.z);
		float num2 = PoseCurve.HeadingOf(val3);
		PooledList<PoseCurve> val4 = Pool.Get<PooledList<PoseCurve>>();
		try
		{
			float[] curveTurnRadiusScales = CurveTurnRadiusScales;
			foreach (float num3 in curveTurnRadiusScales)
			{
				if (TryShortestClearCurve(val, num, val2, val3, num2, maxTurnRadius * num3, alongTheLane: true, float.NegativeInfinity, 4.712389f, val4, out best))
				{
					return true;
				}
			}
			curveTurnRadiusScales = CurveTurnRadiusScales;
			foreach (float num4 in curveTurnRadiusScales)
			{
				if (TryShortestClearCurve(val, num, val2, val3, num2, maxTurnRadius * num4, alongTheLane: false, float.NegativeInfinity, MathF.PI / 2f, val4, out best))
				{
					return true;
				}
			}
			for (int num5 = CurveTurnRadiusScales.Length - 1; num5 >= 0; num5--)
			{
				if (TryShortestClearCurve(val, num, val2, val3, num2, maxTurnRadius * CurveTurnRadiusScales[num5], alongTheLane: true, 4.712389f, float.PositiveInfinity, val4, out best))
				{
					return true;
				}
			}
			if (!allowTurnOnTheSpot)
			{
				return false;
			}
			float num6 = Mathf.Min(arrivalLaneLength, 1f);
			PoseCurve candidate = PoseCurve.TurnWalkTurn(val, num, val2 - val3 * num6, num2);
			candidate.Append(PoseCurve.Piece.Straight, num6);
			if (!IsClearOnNavmesh(in candidate))
			{
				return false;
			}
			best = candidate;
			return true;
		}
		finally
		{
			((IDisposable)val4)?.Dispose();
		}
	}

	private bool TryShortestClearCurve(Vector2 from, float heading, Vector2 stand, Vector2 forward, float forwardHeading, float radius, bool alongTheLane, float turningMoreThan, float turningAtMost, PooledList<PoseCurve> candidates, out PoseCurve best)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		best = default;
		((List<PoseCurve>)(object)candidates).Clear();
		if (alongTheLane)
		{
			AddLaneCurves(from, heading, stand, forward, forwardHeading, radius, candidates);
		}
		else
		{
			AddLaneCurve(from, heading, stand, forward, forwardHeading, radius, 0f, candidates);
		}
		SortByLength(candidates);
		foreach (PoseCurve item in (List<PoseCurve>)(object)candidates)
		{
			PoseCurve candidate = item;
			if (!(candidate.Turning <= turningMoreThan) && !(candidate.Turning > turningAtMost) && IsClearOnNavmesh(in candidate))
			{
				best = candidate;
				return true;
			}
		}
		return false;
	}

	private void AddLaneCurves(Vector2 from, float heading, Vector2 stand, Vector2 forward, float forwardHeading, float radius, PooledList<PoseCurve> candidates)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		AddLaneCurve(from, heading, stand, forward, forwardHeading, radius, arrivalLaneLength, candidates);
		float num = Mathf.Min(arrivalLaneLength, 1f);
		if (num < arrivalLaneLength - 0.01f)
		{
			AddLaneCurve(from, heading, stand, forward, forwardHeading, radius, num, candidates);
		}
	}

	private static void AddLaneCurve(Vector2 from, float heading, Vector2 stand, Vector2 forward, float forwardHeading, float radius, float straight, PooledList<PoseCurve> candidates)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		int count = ((List<PoseCurve>)(object)candidates).Count;
		PoseCurve.AddDubins(from, heading, stand - forward * straight, forwardHeading, radius, candidates);
		for (int i = count; i < ((List<PoseCurve>)(object)candidates).Count; i++)
		{
			PoseCurve value = ((List<PoseCurve>)(object)candidates)[i];
			value.Append(PoseCurve.Piece.Straight, straight);
			((List<PoseCurve>)(object)candidates)[i] = value;
		}
	}

	private static void SortByLength(PooledList<PoseCurve> candidates)
	{
		for (int i = 1; i < ((List<PoseCurve>)(object)candidates).Count; i++)
		{
			PoseCurve value = ((List<PoseCurve>)(object)candidates)[i];
			float length = value.Length;
			int num = i - 1;
			while (num >= 0 && ((List<PoseCurve>)(object)candidates)[num].Length > length)
			{
				((List<PoseCurve>)(object)candidates)[num + 1] = ((List<PoseCurve>)(object)candidates)[num];
				num--;
			}
			((List<PoseCurve>)(object)candidates)[num + 1] = value;
		}
	}

	private bool IsClearOnNavmesh(in PoseCurve candidate)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		NavVector3 navVector = _nextPositionNS;
		ulong startRef = currentPolyRef;
		float length = candidate.Length;
		float num = 0.3f;
		while (true)
		{
			bool flag = num >= length;
			candidate.Sample(flag ? length : num, out var position, out var _);
			NavVector3 navVector2 = new NavVector3(new Vector3(position.x, navVector.y, position.y));
			if (NavVector3.DistanceXZ(navVector, navVector2) > 0.001f)
			{
				if (!SamplePositionPoly(navVector2, out var hitNS, 1f, out var nearestPolyRef, debugDraw: false) || NavVector3.DistanceXZ(hitNS.position, navVector2) > 0.05f)
				{
					return false;
				}
				if (Raycast(ref startRef, navVector, hitNS.position, out var _))
				{
					return false;
				}
				navVector = hitNS.position;
				startRef = nearestPolyRef;
			}
			if (flag)
			{
				break;
			}
			num += 0.3f;
		}
		return true;
	}

	private void BeginCurve(in PoseCurve planned)
	{
		float num = currentSpeed;
		ResetPath();
		followingCurve = true;
		curve = planned;
		curveDistance = 0f;
		curveSpeed = num;
		LastArrival = ArrivalOutcome.Docking;
	}

	private void TickCurve(float deltaTime)
	{
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		float length = curve.Length;
		float speedForGait = GetSpeedForGait(PenalisedGait(Speeds.Walk));
		float num = Mathf.Sqrt(3f * Mathf.Max(0f, length - curveDistance));
		curveSpeed = Mathf.MoveTowards(curveSpeed, Mathf.Min(speedForGait, num), 1.5f * deltaTime);
		curveDistance = Mathf.Min(length, curveDistance + Mathf.Max(curveSpeed, 0.15f) * deltaTime);
		curve.Sample(curveDistance, out var position, out var heading);
		NavVector3 navVector = new NavVector3(new Vector3(position.x, _nextPositionNS.y, position.y));
		Vector2 val = PoseCurve.Direction(heading);
		NavVector3 forwardNS = new NavVector3(new Vector3(val.x, 0f, val.y));
		if (!MoveAlongCurve(navVector, forwardNS, deltaTime))
		{
			return;
		}
		if (NavVector3.DistanceXZ(_nextPositionNS, navVector) > 0.3f)
		{
			if (curveReplansLeft > 0 && TryPlanCurve(allowTurnOnTheSpot: true, out var best))
			{
				curveReplansLeft--;
				BeginCurve(in best);
			}
			else
			{
				ResetPath();
			}
		}
		else if (!(curveDistance < length))
		{
			LastArrival = ArrivalOutcome.Docked;
			ResetPath();
			MoveAlongCurve(_nextPositionNS, arrivalForwardNS, deltaTime);
		}
	}

	private bool MoveAlongCurve(NavVector3 wantedNS, NavVector3 forwardNS, float deltaTime)
	{
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		NavVector3 nextPositionNS = _nextPositionNS;
		if (boundNavmesh == null || !boundNavmesh.IsValid() || corridor == IntPtr.Zero || !boundNavmesh.IsValidPolyRef(currentPolyRef))
		{
			TryBindNavmesh();
			ResetPath();
			return false;
		}
		bool flag = boundNavmesh.CorridorMove(corridor, wantedNS, out var resultPos, out var _, npcDoorsWillOpen);
		RefreshPolyRef();
		if (!flag)
		{
			ResetPath();
			return false;
		}
		_nextPositionNS = resultPos;
		_velocityNS = (_nextPositionNS - nextPositionNS) / Mathf.Max(deltaTime, 0.0001f);
		currentSpeed = (followingCurve ? _velocityNS.Flat().magnitude : 0f);
		Nullable newRotation = null;
		if (_updateRotation && !overrideDirectionWS.HasValue)
		{
			newRotation = Quaternion.LookRotation(NavToWorldDirection(forwardNS));
			cachedSteeringForwardNS = forwardNS;
			hasCachedSteeringForward = true;
		}
		SyncWorldPosWithNavPos(newRotation);
		return true;
	}

	public bool TryOpenDoors()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		if (!canOpenDoors)
		{
			return false;
		}
		Vector3 position = ((Component)baseEntity).transform.position;
		if (!NPCDoorTriggerBox.AnyNear(position))
		{
			return false;
		}
		using (TimeWarning.New("RustNavMeshAgent.TryOpenDoors"))
		{
			bool flag = false;
			PooledList<NPCDoorTriggerBox> val = Pool.Get<PooledList<NPCDoorTriggerBox>>();
			try
			{
				NPCDoorTriggerBox.AllDoors.GetNeighboors(position, (List<NPCDoorTriggerBox>)(object)val);
				foreach (NPCDoorTriggerBox item in (List<NPCDoorTriggerBox>)(object)val)
				{
					flag |= item.TryOpenDoorFor(baseEntity);
				}
				return flag;
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
	}

	private void WriteSpeedSettings(ref PathFollowingSpeed speed, bool autoBraking, float remaining, float stopping)
	{
		speed.desired = AdjustDesiredSpeedWhenSwimming(_desiredSpeed, sprintSpeed);
		speed.emergencyDeceleration = emergencyDeceleration;
		speed.walkSpeed = walkSpeed;
		speed.brakeFloor = Mathf.Min(1f, GetSpeedForGait(minimumGait) * 0.5f);
		speed.slowDownRadius = (letUnityMoveAgentIfPossible ? (2f * agentTypeRadius) : 0f);
		speed.remaining = remaining;
		speed.stopping = stopping;
		speed.unityBraking = AsByte(letUnityMoveAgentIfPossible);
		speed.autoBraking = AsByte(autoBraking);
	}

	private static bool NearFirstCorner(in AgentRow row)
	{
		float num = row.positionNS.x - row.corner0.x;
		float num2 = row.positionNS.z - row.corner0.z;
		return num * num + num2 * num2 <= 0.0625f;
	}

	private static bool ShouldRepullSteeringCorners(in AgentRow row, float time)
	{
		if (row.cornerCount == 0 || NearFirstCorner(in row))
		{
			return true;
		}
		float num = row.positionNS.x - row.lastCornerPullPositionNS.x;
		float num2 = row.positionNS.z - row.lastCornerPullPositionNS.z;
		if (num * num + num2 * num2 >= 0.122499995f)
		{
			return true;
		}
		return time - row.lastCornerPullTime >= 0.25f;
	}

	private unsafe static bool PullCornersIfNeeded(ref AgentRow row, bool steering, float time)
	{
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		if (row.cornersDirty == 0 && (!steering || !ShouldRepullSteeringCorners(in row, time)))
		{
			return false;
		}
		Vector3* ptr = stackalloc Vector3[256];
		byte b = 0;
		int num = ((row.navmesh != IntPtr.Zero) ? RecastWrapper.CorridorFindCornersInJob(row.navmesh, row.corridor, ptr, 256, &b) : 0);
		float num2 = 0f;
		for (int i = 1; i < num; i++)
		{
			num2 += Vector3.Distance(ptr[i - 1], ptr[i]);
		}
		row.cornersDirty = 0;
		row.lastCornerPullPositionNS = row.positionNS;
		row.lastCornerPullTime = time;
		row.lastCornerIsEnd = b;
		row.remainingCornerTailDistance = num2;
		row.cornerCount = num;
		row.corner0 = ((num > 0) ? new NavVector3(*ptr) : default(NavVector3));
		row.corner1 = ((num > 1) ? new NavVector3(ptr[1]) : row.corner0);
		return true;
	}

	private static float RemainingAlongCorners(in AgentRow row)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		if (row.cornerCount != 0)
		{
			return Vector3.Distance(row.positionNS.Value, row.corner0.Value) + row.remainingCornerTailDistance;
		}
		return 0f;
	}

	private static bool PathEnds(in AgentRow row, float remaining)
	{
		if (row.lastCornerIsEnd != 0)
		{
			return remaining <= row.speed.stopping;
		}
		return false;
	}

	private static void AimAtCorners(ref AgentRow row, bool steering, float remaining)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		if (!steering && NearFirstCorner(in row))
		{
			row.cornersDirty = 1;
		}
		row.waypoint = row.corner0.Value;
		row.optimizeTarget = (steering ? row.corner1.Value : default(Vector3));
		if (row.lastCornerIsEnd != 0 && row.cornerCount == 1)
		{
			row.pathFlags |= 2;
		}
		row.speed.remaining = remaining;
	}

	private static bool DecidePathFollowing(ref AgentRow row, float time)
	{
		bool steering = (row.pathFlags & 1) != 0;
		if (PullCornersIfNeeded(ref row, steering, time))
		{
			row.outcome |= 2;
		}
		if (row.cornerCount == 0)
		{
			return false;
		}
		float remaining = RemainingAlongCorners(in row);
		if (PathEnds(in row, remaining))
		{
			return false;
		}
		AimAtCorners(ref row, steering, remaining);
		return true;
	}

	private void WriteStepSettings(ref AgentRow row, float stopping, bool steering)
	{
		byte b = 8;
		if (_updatePosition)
		{
			b |= 1;
		}
		if (_updateRotation)
		{
			b |= 2;
		}
		if (canSwim)
		{
			b |= 0x10;
		}
		byte b2 = 0;
		if (steering)
		{
			b2 |= 0x11;
		}
		if (_autoBraking)
		{
			b2 |= 4;
		}
		if (npcDoorsWillOpen)
		{
			b2 |= 0x20;
		}
		NoteNpcDoors(ref row);
		WriteSpeedSettings(ref row.speed, _autoBraking, 0f, stopping);
		row.stepFlags = b;
		row.stepPathFlags = b2;
		row.opensDoors = AsByte(canOpenDoors);
		row.keepsOffWalls = AsByte(steering && keepBodyOffWalls && HasLiveEntity && transformSlot >= 0 && RecastWrapper.WallsAroundAvailable);
		row.angularSpeed = _angularSpeed;
		row.navmesh = boundNavmesh.NavMeshHandle;
		row.corridor = corridor;
		row.turnRadius = maxTurnRadius;
		row.baseOffset = _baseOffset;
	}

	private void NoteNpcDoors(ref AgentRow row)
	{
		byte b = AsByte(npcDoorsWillOpen);
		if (row.lastCheckedNpcDoors != b)
		{
			row.lastCheckedNpcDoors = b;
			row.lastCheckedFlagStamp = 0u;
			row.checkedEpoch = -1;
		}
	}

	private unsafe static bool CorridorStillHolds(ref AgentRow row, int navmeshEpoch, bool npcDoors)
	{
		if (row.checkedEpoch == navmeshEpoch)
		{
			return true;
		}
		row.checkedEpoch = navmeshEpoch;
		uint num = 0u;
		bool result = RecastWrapper.CorridorIsValidInJob(row.navmesh, row.corridor, int.MaxValue, npcDoors ? 1 : 0, row.lastCheckedFlagStamp, &num) != 0;
		row.lastCheckedFlagStamp = num;
		return result;
	}

	private bool ReplanAfterCorridorBroke()
	{
		if (TryReplanFromHere())
		{
			return true;
		}
		ResetPath();
		return false;
	}

	private bool TryReplanFromHere()
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("Tick.Replan"))
		{
			ulong startRef = currentPolyRef;
			if (boundNavmesh == null || !boundNavmesh.CalculatePath(ref startRef, _nextPositionNS, CurPathNS.GetDestinationNS(), tempPath, npcDoorsWillOpen) || (int)tempPath.status != 0 || !SetPath(tempPath))
			{
				return false;
			}
			return true;
		}
	}

	private bool PlanCrosses(ulong polyRef)
	{
		for (int i = 0; i < CurPathNS.polyRefCount; i++)
		{
			if (CurPathNS.polyRefs[i] == polyRef)
			{
				return true;
			}
		}
		return CurPathNS.polyRefCount == 0;
	}

	private bool TryStitchCorridor()
	{
		if (!boundNavmesh.CorridorOptimizeTopology(corridor, npcDoorsWillOpen))
		{
			return false;
		}
		cornersDirty = true;
		return true;
	}

	private static void QueueStepFromRow(ref AgentRow row, float deltaTime)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		row.flags = row.stepFlags;
		row.pathFlags = (byte)(row.stepPathFlags | 0x80 | ((row.hasSteeringForward != 0) ? 8 : 0));
		row.rotation = Quaternion.identity;
		row.maxDegreesDelta = row.angularSpeed * deltaTime;
		row.space = 0;
		row.forward = row.steeringForwardNS.Value;
		row.moved = -1;
		row.adjustment = 0;
		row.outcome = 0;
	}

	private unsafe void QueuePathFollowing(float stopping, bool steering, float deltaTime, bool decideInStep, float remaining, bool faceOverride, ref Nullable pendingRotation)
	{
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		if (transformSlot < 0)
		{
			return;
		}
		bool value = decideInStep && !OnNavmeshThatCanMove;
		if (canSwim)
		{
			slotSwims[transformSlot] = TakeWaterSample();
		}
		ref AgentRow reference = ref rows[transformSlot];
		WriteStepSettings(ref reference, stopping, steering);
		if (reference.keepsOffWalls != 0)
		{
			fixed (BodyWalls* body = &slotBodies[transformSlot])
			{
				WriteBodySize(body);
			}
		}
		QueueStepFromRow(ref reference, deltaTime);
		if (OnMovingNavmesh)
		{
			reference.space = ushort.MaxValue;
			reference.pathFlags |= 8;
			if (steering && reference.hasSteeringForward == 0)
			{
				reference.forward = forward.Value;
			}
		}
		if (pendingRotation.HasValue)
		{
			value = false;
			reference.rotation = pendingRotation.Value;
			pendingRotation = null;
			reference.flags |= (byte)((reference.hasOverrideDirection != 0) ? 64 : 32);
			if (steering)
			{
				reference.pathFlags |= 8;
				reference.forward = WorldToNavDirection(reference.rotation * Vector3.forward).Value;
			}
		}
		reference.faceInStep = AsByte(faceOverride);
		if (!decideInStep)
		{
			reference.pathFlags &= 127;
			AimAtCorners(ref reference, steering, remaining);
		}
		reference.stepsFromRow = AsByte(value);
		MarkStepQueued(transformSlot, 1);
	}

	private static void EnsureMovementQueries(int needed)
	{
		if (movementQueries == null)
		{
			movementQueries = new IntPtr[JobsUtility.ThreadIndexCount];
		}
		try
		{
			for (int i = 0; i < needed; i++)
			{
				if (!(movementQueries[i] != IntPtr.Zero))
				{
					movementQueries[i] = RecastWrapper.CreateMovementQuery();
					if (movementQueries[i] == IntPtr.Zero)
					{
						throw new OutOfMemoryException("Could not allocate movement query scratch storage.");
					}
				}
			}
		}
		catch
		{
			DisposeMovementQueries();
			throw;
		}
	}

	private static void DisposeMovementQueries()
	{
		if (movementQueries == null)
		{
			return;
		}
		IntPtr[] array = movementQueries;
		foreach (IntPtr intPtr in array)
		{
			if (intPtr != IntPtr.Zero)
			{
				RecastWrapper.FreeMovementQuery(intPtr);
			}
		}
		movementQueries = null;
	}

	private unsafe static void CalculatePathFollowing(ref AgentRow row, IntPtr query, BodyWalls* body, Quaternion currentRotation, in StepFrame frame)
	{
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0262: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_0265: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0239: Unknown result type (might be due to invalid IL or missing references)
		//IL_023b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0255: Unknown result type (might be due to invalid IL or missing references)
		//IL_0257: Unknown result type (might be due to invalid IL or missing references)
		float deltaTime = frame.deltaTime;
		if (!CorridorStillHolds(ref row, frame.navmeshEpoch, (row.pathFlags & 0x20) != 0))
		{
			row.outcome |= 4;
			StopKeepingHeldRotation(ref row);
			return;
		}
		if ((row.pathFlags & 0x80) != 0 && !DecidePathFollowing(ref row, frame.time))
		{
			row.outcome |= 1;
			StopKeepingHeldRotation(ref row);
			return;
		}
		if (row.keepsOffWalls != 0 && body != null && GatherBodyWallsInStep(body, ref row, frame.navmeshEpoch, deltaTime))
		{
			row.pathFlags |= 64;
		}
		row.speed.current = row.speed.Advance(deltaTime, out row.adjustment);
		Vector3 value = row.positionNS.Value;
		Vector3 val = row.waypoint - value;
		val.y = 0f;
		float magnitude = val.magnitude;
		float num = row.speed.current * deltaTime;
		if ((row.pathFlags & 2) != 0)
		{
			num = Mathf.Clamp(num, 0f - magnitude, magnitude);
		}
		Vector3 delta = ((magnitude > 1E-05f) ? (val * (num / magnitude)) : Vector3.zero);
		row.velocityNS = new NavVector3(delta / deltaTime);
		bool flag = (row.pathFlags & 1) != 0;
		bool flag2 = false;
		if (flag)
		{
			if (row.deviation != 0f && Mathf.Abs(row.speed.remaining - Vector3.Distance(value, row.destination)) < 5f)
			{
				delta = float3.op_Implicit(math.mul(quaternion.AxisAngle(math.up(), row.deviation * (MathF.PI / 180f)), float3.op_Implicit(delta)));
			}
			float num2 = SteeringTurnRadius(row.speed.remaining, row.turnRadius, (row.pathFlags & 4) != 0);
			Vector3 positionNS = (((row.pathFlags & 8) != 0) ? row.forward : (currentRotation * Vector3.forward));
			delta = RotateTowardsFlat(new NavVector3(positionNS), new NavVector3(delta), row.speed.current / num2 * deltaTime).Value * delta.magnitude;
			BodyWalls* ptr = (((row.pathFlags & 0x40) != 0) ? body : null);
			if (body != null)
			{
				flag2 = TurnRoundWhereTheBodyFits(ptr, ref body->turnRound, ref row, ref delta, positionNS, val, num2, deltaTime);
			}
			if (!flag2 && ptr != null)
			{
				flag2 = KeepBodyOffWalls(ptr, ref row, ref delta, positionNS, val, deltaTime);
			}
		}
		MoveCorridor(ref row, query, value + delta);
		delta.y = 0f;
		if ((row.flags & 0x40) != 0)
		{
			return;
		}
		if ((row.flags & 2) != 0 && (delta.sqrMagnitude > 1E-06f || (flag2 && delta.sqrMagnitude > 0f)))
		{
			row.rotation = quaternion.op_Implicit(quaternion.LookRotationSafe(float3.op_Implicit(delta), math.up()));
			if (flag)
			{
				row.forward = delta.normalized;
			}
			else
			{
				row.flags |= 4;
			}
		}
		else if ((row.flags & 0x20) != 0)
		{
			row.flags |= 64;
			row.flags &= 251;
		}
		else
		{
			row.flags &= 253;
		}
	}

	private static void StopKeepingHeldRotation(ref AgentRow row)
	{
		row.flags = (byte)(((row.flags & 0x60) != 0) ? 66 : 0);
	}

	private static void CalculateDeltaMove(ref AgentRow row, IntPtr query)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		MoveCorridor(ref row, query, row.waypoint);
	}

	private unsafe static void MoveCorridor(ref AgentRow row, IntPtr query, Vector3 target)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = target;
		Vector3 value = row.positionNS.Value;
		Vector3 optimizeTarget = row.optimizeTarget;
		row.moved = RecastWrapper.CorridorMoveWithQuery(row.navmesh, row.corridor, query, &val, ((row.pathFlags & 0x10) != 0) ? (&optimizeTarget) : null, 20f, &value, ((row.pathFlags & 0x20) != 0) ? 1 : 0);
		row.polyRef = RecastWrapper.CorridorGetFirstPoly(row.corridor);
		if (row.moved != 0)
		{
			row.positionNS = new NavVector3(value);
		}
	}

	private void ApplyPathFollowingResult(in LandedStep step)
	{
		LandPathStep(ref Row);
		if (step.moved == 0)
		{
			ResetPath();
		}
	}

	public bool Pause(object source)
	{
		bool wasPaused = pausingSources.Count > 0;
		bool result = pausingSources.Add(source);
		OnChange(wasPaused);
		return result;
	}

	public bool Unpause(object source)
	{
		bool wasPaused = pausingSources.Count > 0;
		bool result = pausingSources.Remove(source);
		OnChange(wasPaused);
		return result;
	}

	private void OnChange(bool wasPaused)
	{
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		Row.paused = AsByte(pausingSources.Count > 0);
		if (!wasPaused && pausingSources.Count > 0)
		{
			ResetPath();
		}
		else
		{
			if (!wasPaused || pausingSources.Count != 0)
			{
				return;
			}
			if (!placedWhilePaused && StandsOnItsNavPosition())
			{
				EnsureAnchorValid();
				return;
			}
			placedWhilePaused = false;
			LandOwnUpdate();
			Vector3 position = ((Component)this).transform.position;
			if (IsSwimming)
			{
				position.y = WaterLevel.GetWaterInfo(position, waves: false, volumes: false).terrainHeight;
			}
			bool flag = Warp(WorldToNavSpace(position));
			if (AI.logIssues && !flag)
			{
				Debug.LogError((object)$"Failed to reproject {((Object)baseEntity).name} to current position {((Component)this).transform.position} after unpausing.", (Object)(object)this);
			}
		}
	}

	private static AgentRow NewRow()
	{
		return new AgentRow
		{
			cornersDirty = 1,
			checkedEpoch = -1,
			anchorCheckedTileDataVersion = -1,
			stoppingDistanceOverride = -1f
		};
	}

	private static byte AsByte(bool value)
	{
		if (!value)
		{
			return 0;
		}
		return 1;
	}

	private static bool IsSettled(in AgentRow row)
	{
		if (row.followingPath == 0 && row.settled != 0 && row.followingCurve == 0 && (row.eyesLead == 0 || row.hasOverrideDirection != 0) && row.speed.current == 0f && row.positionNS == row.previousPositionNS)
		{
			return row.velocityNS == NavVector3.zero;
		}
		return false;
	}

	private static bool StillTurnsToFace(in AgentRow row)
	{
		if (row.hasOverrideDirection != 0 && row.facesOverride == 0)
		{
			return row.updatesRotation != 0;
		}
		return false;
	}

	private static bool FollowsFromRow(in AgentRow row)
	{
		if (row.followingPath != 0 && row.stepsFromRow != 0 && (row.followingCurve | row.isStopped | row.paused) == 0 && (row.eyesLead == 0 || row.hasOverrideDirection != 0))
		{
			return row.lastArrival != 1;
		}
		return false;
	}

	public void RowIsStale()
	{
		ref AgentRow row = ref Row;
		row.settled = 0;
		row.stepsFromRow = 0;
		row.facesOverride = 0;
		row.eyesLead = AsByte(isScientist && senses != null);
	}

	private void SetStepSetting(ref float setting, float value)
	{
		if (setting != value)
		{
			setting = value;
			RowIsStale();
		}
	}

	public void SensesTookTarget()
	{
		if (isScientist)
		{
			RowIsStale();
		}
	}

	private void RefreshPolyRef()
	{
		Row.polyRef = ((corridor != IntPtr.Zero) ? RecastWrapper.CorridorGetFirstPoly(corridor) : 0);
	}

	void ResettableFloat.IOwner.OnValueChanged(ResettableFloat changed)
	{
		ref AgentRow row = ref Row;
		row.speed.acceleration = _acceleration.Value;
		row.speed.deceleration = deceleration.Value;
		if (changed == desiredSwimDepth)
		{
			RowIsStale();
		}
	}

	private static float GetBrakingDistance(float speed, float brakingDeceleration)
	{
		float num = speed / Mathf.Max(brakingDeceleration, 0.001f);
		return 0.5f * brakingDeceleration * num * num;
	}

	public bool IsFasterThan(Speeds gait)
	{
		float speedForGait = GetSpeedForGait(gait);
		if (!(currentSpeed > speedForGait))
		{
			if (hasPath && !isStopped && !IsPaused)
			{
				return speed > speedForGait;
			}
			return false;
		}
		return true;
	}

	public float GetSpeedForGait(Speeds gait)
	{
		return gait switch
		{
			Speeds.Sneak => sneakSpeed, 
			Speeds.Walk => walkSpeed, 
			Speeds.Jog => jogSpeed, 
			Speeds.Run => runSpeed, 
			Speeds.Sprint => sprintSpeed, 
			Speeds.FullSprint => fullSprintSpeed, 
			_ => walkSpeed, 
		};
	}

	public Speeds PenalisedGait(Speeds gait)
	{
		Speeds num = gait - gaitPenalty;
		Speeds speeds = ((gait == Speeds.FullSprint) ? Speeds.FullSprint : Speeds.Sprint);
		return (Speeds)Mathf.Clamp((int)num, (int)minimumGait, (int)speeds);
	}

	public void SetGait(Speeds gait)
	{
		speed = GetSpeedForGait(PenalisedGait(gait));
	}

	public void SetSpeedRatio(float ratio, Speeds minSpeed = Speeds.Sneak, Speeds maxSpeed = Speeds.Sprint, int offset = 0)
	{
		if (maxSpeed < minSpeed)
		{
			minSpeed = maxSpeed;
		}
		int num = Mathf.FloorToInt(Mathf.Lerp((float)minSpeed, (float)maxSpeed, ratio));
		num = Mathf.Clamp(num + offset, (int)minSpeed, (int)maxSpeed);
		SetGait((Speeds)num);
	}

	public void AdjustCurrentSpeedFromDesiredSpeed(NavVector3 position, bool shouldStopAtDestination, float remainingDistance, float stoppingDistance, float dt)
	{
		using (TimeWarning.New("Tick.SpeedAdjust"))
		{
			PathFollowingSpeed pathFollowingSpeed = Row.speed;
			WriteSpeedSettings(ref pathFollowingSpeed, shouldStopAtDestination, remainingDistance, stoppingDistance);
			currentSpeed = pathFollowingSpeed.Advance(dt, out var _);
		}
	}

	public float RestingDistance(float stoppingDistance)
	{
		if (!IsSteering)
		{
			return stoppingDistance;
		}
		return Mathf.Max(maxTurnRadius, stoppingDistance);
	}

	private static float SteeringTurnRadius(float remaining, float turnRadius, bool braking)
	{
		if (!braking)
		{
			return turnRadius;
		}
		return Mathx.RemapValClamped(remaining, turnRadius * 2f, 0f, turnRadius, 0.001f);
	}

	public unsafe bool TryGetRestingPoint(float restingDistance, out Vector3 pointWS, out Vector3 headingWS)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		pointWS = default;
		headingWS = default;
		if (!followingPath || cornersDirty || !lastCornerIsEnd || Row.cornerCount == 0 || boundNavmesh == null || !boundNavmesh.IsValid())
		{
			return false;
		}
		Vector3* ptr = stackalloc Vector3[256];
		byte b = 0;
		int num = RecastWrapper.CorridorFindCornersInJob(boundNavmesh.NavMeshHandle, corridor, ptr, 256, &b);
		if (num == 0 || b == 0)
		{
			return false;
		}
		float num2 = restingDistance;
		NavVector3 navVector = new NavVector3(ptr[num - 1]);
		for (int num3 = num - 1; num3 >= 0; num3--)
		{
			NavVector3 navVector2 = ((num3 > 0) ? new NavVector3(ptr[num3 - 1]) : _nextPositionNS);
			float num4 = NavVector3.Distance(navVector2, navVector);
			if (num4 >= num2)
			{
				float num5 = ((num4 > 0.0001f) ? (num2 / num4) : 0f);
				pointWS = NavToWorldSpace(navVector + (navVector2 - navVector) * num5);
				headingWS = NavToWorldDirection(navVector - navVector2);
				return true;
			}
			num2 -= num4;
			navVector = navVector2;
		}
		return false;
	}

	public bool TryPredictTurningRest(Vector3 fromWS, Vector3 forwardWS, Vector3 destinationWS, float stoppingDistance, bool braking, out Vector3 restWS, out Vector3 headingWS)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		restWS = default;
		headingWS = default;
		if (!IsSteering || !TrySteerToRest(WorldToNavSpace(fromWS).Value, WorldToNavDirection(forwardWS).Value, WorldToNavSpace(destinationWS).Value, RestingDistance(stoppingDistance), braking, out var rest, out var heading))
		{
			return false;
		}
		restWS = NavToWorldSpace(new NavVector3(rest));
		headingWS = NavToWorldDirection(new NavVector3(heading));
		return true;
	}

	public bool TryGetTurningRestingPoint(float restingDistance, out Vector3 pointWS, out Vector3 headingWS)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		pointWS = default;
		headingWS = default;
		if (!IsSteering || !followingPath)
		{
			return false;
		}
		NavVector3 navVector;
		if (!cornersDirty && lastCornerIsEnd && Row.cornerCount == 1)
		{
			navVector = Row.corner0;
		}
		else
		{
			if (!cornersDirty || CurPathNS.corners.Count != 2)
			{
				return false;
			}
			navVector = CurPathNS.corners[1];
		}
		if (!TrySteerToRest(_nextPositionNS.Value, SteeringForwardNS.Value, navVector.Value, restingDistance, _autoBraking, out var rest, out var heading))
		{
			return false;
		}
		pointWS = NavToWorldSpace(new NavVector3(rest));
		headingWS = NavToWorldDirection(new NavVector3(heading));
		return true;
	}

	private bool TrySteerToRest(Vector3 from, Vector3 forward, Vector3 to, float restingDistance, bool braking, out Vector3 rest, out Vector3 heading)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = from;
		Vector3 facing = Vector3Ex.WithY(forward, 0f);
		rest = default;
		heading = default;
		Vector3 val2 = Vector3Ex.WithY(to - from, 0f);
		float magnitude = val2.magnitude;
		if (magnitude <= restingDistance || !TurnRoundAt(from, facing, to, SteeringTurnRadius(magnitude, maxTurnRadius, braking), out var turn))
		{
			return false;
		}
		for (int i = 0; i < 64; i++)
		{
			Vector3 val3 = Vector3Ex.WithY(to - val, 0f);
			float magnitude2 = val3.magnitude;
			if (magnitude2 <= restingDistance)
			{
				rest = Vector3Ex.WithY(val, to.y);
				heading = facing;
				return i > 0;
			}
			Vector3 val4 = val3 / magnitude2;
			float num = 0.25f / SteeringTurnRadius(magnitude2, maxTurnRadius, braking);
			if (facing.sqrMagnitude < 0.0001f || Vector3.Dot(facing.normalized, val4) >= Mathf.Cos(num))
			{
				rest = to - val4 * restingDistance;
				heading = val4;
				return i > 0;
			}
			if (!TurnRoundStep(ref turn, ref facing, val4, num))
			{
				facing = RotateTowardsFlat(new NavVector3(facing), new NavVector3(val4), num).Value;
			}
			val += facing * 0.25f;
		}
		return false;
	}

	public NavVector3 AdjustMovementForSteering(NavVector3 deltaNS)
	{
		return AdjustMovementForSteering(deltaNS, null);
	}

	public NavVector3 AdjustMovementForSteering(NavVector3 deltaNS, float? remainingDistanceHint)
	{
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("AdjustMovementForSteering"))
		{
			NavVector3 targetNS = deltaNS;
			float num = remainingDistanceHint ?? remainingDistance;
			if (currentDeviation != 0f && Mathf.Abs(num - NavVector3.Distance(_nextPositionNS, CurPathNS.GetDestinationNS())) < 5f)
			{
				targetNS = Quaternion.AngleAxis(currentDeviation, Vector3.up) * deltaNS;
			}
			float num2 = SteeringTurnRadius(num, maxTurnRadius, _autoBraking);
			float num3 = currentSpeed / num2;
			return RotateTowardsFlat(SteeringForwardNS, targetNS, num3 * Time.deltaTime) * targetNS.magnitude;
		}
	}

	private static NavVector3 RotateTowardsFlat(NavVector3 currentNS, NavVector3 targetNS, float maxRadiansDelta)
	{
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		float x = currentNS.x;
		float z = currentNS.z;
		float x2 = targetNS.x;
		float z2 = targetNS.z;
		float num = Mathf.Sqrt(x * x + z * z);
		float num2 = Mathf.Sqrt(x2 * x2 + z2 * z2);
		if (num < 1E-06f || num2 < 1E-06f)
		{
			return targetNS.NormalizeXZ();
		}
		x /= num;
		z /= num;
		x2 /= num2;
		z2 /= num2;
		if (x * x2 + z * z2 >= Mathf.Cos(maxRadiansDelta))
		{
			return new NavVector3(new Vector3(x2, 0f, z2));
		}
		float num3 = ((x * z2 - z * x2 >= 0f) ? maxRadiansDelta : (0f - maxRadiansDelta));
		float num4 = Mathf.Cos(num3);
		float num5 = Mathf.Sin(num3);
		return new NavVector3(new Vector3(x * num4 - z * num5, 0f, x * num5 + z * num4));
	}

	private static bool WaterSampleIsDue(in AgentRow row, in SwimState swim)
	{
		if ((row.stepFlags & 0x10) == 0)
		{
			return false;
		}
		if (row.positionNS.y < swim.target != (swim.swimming != 0))
		{
			return true;
		}
		float num = row.positionNS.x - swim.sampledX;
		float num2 = row.positionNS.z - swim.sampledZ;
		return num * num + num2 * num2 >= 0.25f;
	}

	public Vector3 CalculateSwimmingWorldPosition()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("RustNavMeshAgent.CalculateSwimmingWorldPosition"))
		{
			SwimState swim = TakeWaterSample();
			return PlaceOnNavmesh(16, _nextPositionNS.Value, 0f, in swim, NavToWorldNow, ((Component)baseEntity).transform.position.y, Time.deltaTime);
		}
	}

	public float AdjustDesiredSpeedWhenSwimming(float desiredGroundSpeed, float groundSprintSpeed)
	{
		if (!IsSwimming || desiredGroundSpeed <= 0f)
		{
			return desiredGroundSpeed;
		}
		if (!(desiredGroundSpeed < groundSprintSpeed))
		{
			return swimSprintSpeed;
		}
		return swimSpeed;
	}

	public bool IsPositionOnFavoredTerrain(NavVector3 positionNS)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		return IsPositionOnFavoredTerrain(NavToWorldSpace(positionNS));
	}

	public bool IsPositionOnFavoredTerrain(Vector3 positionWS)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("IsPositionOnFavoredTerrain"))
		{
			return IsPositionAtTopologyRequirement(positionWS, preferedTopology) && IsPositionABiomeRequirement(positionWS, preferedBiome);
		}
	}

	public bool IsPositionAtTopologyRequirement(NavVector3 positionNS, Enum topologyRequirement)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return IsPositionAtTopologyRequirement(NavToWorldSpace(positionNS), topologyRequirement);
	}

	public bool IsPositionAtTopologyRequirement(Vector3 positionWS, Enum topologyRequirement)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("IsPositionAtTopologyRequirement"))
		{
			if ((Object)(object)TerrainMeta.TopologyMap == (Object)null)
			{
				return false;
			}
			Enum val = (Enum)TerrainMeta.TopologyMap.GetTopology(positionWS);
			if ((topologyRequirement & val) == 0)
			{
				return false;
			}
			return true;
		}
	}

	public bool IsPositionABiomeRequirement(NavVector3 positionNS, Enum biomeRequirement)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return IsPositionABiomeRequirement(NavToWorldSpace(positionNS), biomeRequirement);
	}

	public bool IsPositionABiomeRequirement(Vector3 positionWS, Enum biomeRequirement)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("IsPositionABiomeRequirement"))
		{
			if ((int)biomeRequirement == 0)
			{
				return true;
			}
			if ((Object)(object)TerrainMeta.BiomeMap == (Object)null)
			{
				return false;
			}
			Enum val = (Enum)TerrainMeta.BiomeMap.GetBiomeMaxType(positionWS);
			if ((biomeRequirement & val) == 0)
			{
				return false;
			}
			return true;
		}
	}

	public bool IsPositionASplatRequirement(NavVector3 positionNS, Enum splatRequirement)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		return IsPositionASplatRequirement(NavToWorldSpace(positionNS), splatRequirement);
	}

	public bool IsPositionASplatRequirement(Vector3 positionWS, Enum splatRequirement)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("IsPositionASplatRequirement"))
		{
			if ((int)splatRequirement == 0)
			{
				return true;
			}
			if ((Object)(object)TerrainMeta.SplatMap == (Object)null)
			{
				return false;
			}
			Enum val = (Enum)TerrainMeta.SplatMap.GetSplatMaxType(positionWS);
			if ((splatRequirement & val) == 0)
			{
				return false;
			}
			return true;
		}
	}

	public bool IsInWater(NavVector3 positionNS)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		return IsInWater(NavToWorldSpace(positionNS));
	}

	public bool IsInWater(Vector3 positionWS)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("IsInWater"))
		{
			if ((Object)(object)baseEntity.GetParentEntity() != (Object)null)
			{
				return false;
			}
			if (WaterLevel.GetWaterDepth(positionWS, waves: false, volumes: false) >= 0.3f)
			{
				return true;
			}
			return false;
		}
	}

	public bool SampleGroundPositionWithPhysics(Vector3 positionWS, out NavGroundHit hitInfoNS, float maxDistance = 2f, float radius = 0f, int layerMask = 1503731969)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return SampleGroundPositionWithPhysics(WorldToNavSpace(positionWS), out hitInfoNS, maxDistance, radius, layerMask);
	}

	public bool SampleGroundPositionWithPhysics(NavVector3 positionNS, out NavGroundHit hitInfoNS, float maxDistance = 2f, float radius = 0f, int layerMask = 1503731969)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("SampleGroundPositionWithPhysics"))
		{
			Vector3 val = NavToWorldSpace(positionNS) + Vector3.up * radius * 1.5f;
			float maxDistance2 = maxDistance + radius * 1.5f;
			bool flag = GamePhysics.TraceRealm(GamePhysics.Realm.Server, new Ray(val, Vector3.down), radius, out var hitInfo, maxDistance2, layerMask, (QueryTriggerInteraction)1);
			hitInfoNS = new NavGroundHit
			{
				distance = hitInfo.distance,
				collider = hitInfo.collider,
				rawHitWS = hitInfo
			};
			if (!flag)
			{
				hitInfoNS.point = positionNS;
				hitInfoNS.normal = NavVector3.up;
				return false;
			}
			hitInfoNS.point = WorldToNavSpace(hitInfo.point);
			hitInfoNS.normal = WorldToNavDirection(hitInfo.normal);
			if (radius > 0f && hitInfoNS.distance <= 0f)
			{
				hitInfoNS.point = positionNS;
			}
			return true;
		}
	}

	public static void LandQueuedMoves()
	{
		if (pendingTransformUpdates != 0)
		{
			FlushTransformBatch();
		}
	}

	public void Face(Quaternion rotation)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		AgentTransform.rotation = rotation;
		hasCachedSteeringForward = false;
		RowIsStale();
		DropTurnRound();
		if (HasPendingTransform)
		{
			ref AgentRow reference = ref rows[transformSlot];
			reference.flags &= 153;
			reference.maxDegreesDelta = 0f;
			reference.faceInStep = 0;
		}
	}

	public void Place(Vector3 positionWS)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		Place(positionWS, AgentTransform.rotation);
	}

	public void Place(Vector3 positionWS, Quaternion rotation)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		DiscardOwnUpdate();
		AgentTransform.SetPositionAndRotation(positionWS, rotation);
		hasCachedSteeringForward = false;
		RowIsStale();
		if (IsPaused)
		{
			placedWhilePaused = true;
		}
		else
		{
			Warp(positionWS);
		}
	}

	private bool StandsOnItsNavPosition()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		if (!_updatePosition)
		{
			return false;
		}
		Vector3 val = AgentTransform.position - NavToWorldSpace(_nextPositionNS + NavVector3.up * _baseOffset);
		if (canSwim)
		{
			val.y = 0f;
		}
		return val.sqrMagnitude < 0.0001f;
	}

	private static void EnsureResidentCapacity(int needed)
	{
		if (residentAgents == null || needed > residentAgents.Length)
		{
			int newSize = Mathf.NextPowerOfTwo(needed + 32);
			slotGeneration++;
			Array.Resize(ref residentAgents, newSize);
			Array.Resize(ref rows, newSize);
			Array.Resize(ref slotPending, newSize);
			Array.Resize(ref slotSwims, newSize);
			Array.Resize(ref slotArrivals, newSize);
			Array.Resize(ref slotBodies, newSize);
			Array.Resize(ref landedSteps, newSize);
		}
	}

	private void JoinMovementTransforms()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		if (transformSlot < 0)
		{
			if (!movementTransforms.isCreated)
			{
				movementTransforms = new TransformAccessArray(128, -1);
			}
			EnsureResidentCapacity(residentCount + 1);
			transformSlot = residentCount++;
			movementTransforms.Add(AgentTransform);
			residentAgents[transformSlot] = this;
			rows[transformSlot] = shadowRow;
			rows[transformSlot].settled = 0;
			rows[transformSlot].stepsFromRow = 0;
			slotPending[transformSlot] = 0;
			slotSwims[transformSlot] = default;
			slotArrivals[transformSlot] = shadowArrival;
			slotBodies[transformSlot] = default;
		}
	}

	private void LeaveMovementTransforms()
	{
		if (transformSlot < 0)
		{
			return;
		}
		try
		{
			LandOwnUpdate();
		}
		finally
		{
			if (transformSlot >= 0)
			{
				ReleaseTransformSlot();
			}
		}
	}

	private void ReleaseTransformSlot()
	{
		int num = transformSlot;
		int num2 = --residentCount;
		slotGeneration++;
		movementTransforms.RemoveAtSwapBack(num);
		shadowRow = rows[num];
		shadowArrival = slotArrivals[num];
		RustNavMeshAgent rustNavMeshAgent = residentAgents[num2];
		residentAgents[num] = rustNavMeshAgent;
		rows[num] = rows[num2];
		slotPending[num] = slotPending[num2];
		slotSwims[num] = slotSwims[num2];
		slotArrivals[num] = slotArrivals[num2];
		slotBodies[num] = slotBodies[num2];
		slotBodies[num2] = default;
		rustNavMeshAgent.transformSlot = num;
		residentAgents[num2] = null;
		slotPending[num2] = 0;
		transformSlot = -1;
	}

	private void ForgetBodyWalls()
	{
		if (transformSlot >= 0)
		{
			slotBodies[transformSlot].tileCount = 0;
			slotBodies[transformSlot].count = 0;
		}
	}

	private static void BeginStep(ref AgentRow row)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		row.flags = 0;
		row.pathFlags = 0;
		row.adjustment = 0;
		row.outcome = 0;
		row.moved = 0;
		row.space = 0;
		row.maxDegreesDelta = 0f;
		row.rotation = default;
		row.forward = default;
		row.faceInStep = 0;
	}

	private static void QueueTurnToFace(ref AgentRow row, int slot, byte queuedBy)
	{
		BeginStep(ref row);
		row.flags = 66;
		row.faceInStep = 1;
		MarkStepQueued(slot, queuedBy);
	}

	private static void MarkStepQueued(int slot, byte queuedBy)
	{
		slotPending[slot] = queuedBy;
		pendingTransformUpdates++;
	}

	private static byte HoldRotation(byte flags)
	{
		return (byte)((flags | 2 | 0x40) & -37);
	}

	private static void FaceOverride(ref AgentRow row, Quaternion current, in float4x4 navToWorld, float dt)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		quaternion val = quaternion.LookRotationSafe(new float3(row.overrideDirectionWS.x, 0f, row.overrideDirectionWS.z), math.up());
		quaternion val2 = quaternion.op_Implicit(RotateTowards(quaternion.op_Implicit(current), val, row.angularSpeed * dt));
		row.facesOverride = AsByte(math.abs(math.dot(val2.value, val.value)) > 0.999999f);
		row.rotation = quaternion.op_Implicit((row.facesOverride != 0) ? val : val2);
		row.hasSteeringForward = 0;
		row.flags = HoldRotation(row.flags);
		if ((row.flags & 8) != 0 && (row.pathFlags & 1) != 0)
		{
			float3 val3 = math.mul(quaternion.op_Implicit(row.rotation), new float3(0f, 0f, 1f));
			if (row.space != 0)
			{
				val3 = math.mul(math.transpose(new float3x3(navToWorld)), val3);
			}
			row.pathFlags |= 8;
			row.forward = float3.op_Implicit(val3);
		}
	}

	private void QueueRotationOverride(Quaternion rotation)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		if (transformSlot >= 0)
		{
			ref AgentRow reference = ref rows[transformSlot];
			if (slotPending[transformSlot] != 0)
			{
				reference.rotation = rotation;
				reference.flags = HoldRotation(reference.flags);
				return;
			}
			BeginStep(ref reference);
			reference.rotation = rotation;
			reference.flags = 66;
			MarkStepQueued(transformSlot, 1);
		}
	}

	private SwimState TakeWaterSample()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		NavVector3 nextPositionNS = _nextPositionNS;
		WaterLevel.WaterInfo waterInfo = WaterLevel.GetWaterInfo(NavToWorldSpace(nextPositionNS), waves: false, volumes: false);
		float value = desiredSwimDepth.Value;
		bool value2 = (IsSwimming = waterInfo.currentDepth > value);
		return new SwimState
		{
			swimming = AsByte(value2),
			target = waterInfo.surfaceLevel - value,
			floor = waterInfo.terrainHeight,
			sampledX = nextPositionNS.x,
			sampledZ = nextPositionNS.z
		};
	}

	private bool QueueDeltaMove(NavVector3 deltaNS)
	{
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_023e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		if (!inEnabledSet)
		{
			return false;
		}
		if (HasPendingTransform && (rows[transformSlot].flags & 0x80) == 0)
		{
			LandOwnUpdate();
		}
		if (boundNavmesh == null || !boundNavmesh.IsValid())
		{
			TryBindNavmesh();
		}
		if (boundNavmesh == null || corridor == IntPtr.Zero)
		{
			return false;
		}
		if (HasStaleAnchor)
		{
			TryBindNavmesh();
			ResetPath();
			return true;
		}
		if (!letUnityMoveAgentIfPossible && canSteer && !IsPaused)
		{
			deltaNS = AdjustMovementForSteering(deltaNS, null);
		}
		NavVector3 flatOffsetNS = deltaNS.Flat();
		bool flag = TurnsWithMove(flatOffsetNS);
		bool interpolates = letUnityMoveAgentIfPossible || !canSteer;
		if (HasPendingTransform)
		{
			ref AgentRow reference = ref rows[transformSlot];
			if ((reference.flags & 0x80) != 0 && reference.navmesh == boundNavmesh.NavMeshHandle)
			{
				ref Vector3 waypoint = ref reference.waypoint;
				waypoint += deltaNS.Value;
				if (_updatePosition)
				{
					reference.flags |= 1;
				}
				if (flag && (reference.flags & 0x40) == 0)
				{
					TurnWithStep(ref reference, flatOffsetNS, interpolates);
				}
				if (npcDoorsWillOpen)
				{
					reference.pathFlags |= 32;
				}
				return true;
			}
			LandOwnUpdate();
		}
		byte b = 128;
		if (_updatePosition)
		{
			b |= 1;
		}
		if (canSwim)
		{
			b |= 0x10;
		}
		byte b2 = 0;
		if (npcDoorsWillOpen)
		{
			b2 |= 0x20;
		}
		if (canSwim)
		{
			slotSwims[transformSlot] = TakeWaterSample();
		}
		ref AgentRow reference2 = ref rows[transformSlot];
		BeginStep(ref reference2);
		reference2.rotation = Quaternion.identity;
		reference2.flags = b;
		reference2.space = QueuedSpace;
		reference2.navmesh = boundNavmesh.NavMeshHandle;
		reference2.corridor = corridor;
		reference2.waypoint = (_nextPositionNS + deltaNS).Value;
		reference2.baseOffset = _baseOffset;
		reference2.moved = -1;
		reference2.pathFlags = b2;
		if (flag)
		{
			TurnWithStep(ref reference2, flatOffsetNS, interpolates);
		}
		MarkStepQueued(transformSlot, 1);
		return true;
	}

	private void TurnWithStep(ref AgentRow row, NavVector3 flatOffsetNS, bool interpolates)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		row.rotation = Quaternion.LookRotation(flatOffsetNS.Value);
		row.forward = flatOffsetNS.NormalizeXZ().Value;
		row.maxDegreesDelta += _angularSpeed * Time.deltaTime;
		row.flags |= 2;
		if (interpolates)
		{
			row.flags |= 4;
		}
		else
		{
			row.flags &= 251;
		}
	}

	private unsafe static void CalculateMovement(ref AgentRow row, IntPtr query, BodyWalls* body, Quaternion current, in StepFrame frame)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		if ((row.flags & 8) != 0)
		{
			CalculatePathFollowing(ref row, query, body, current, in frame);
			return;
		}
		CalculateDeltaMove(ref row, query);
		if ((row.flags & 0x42) == 2 && row.moved == 0)
		{
			row.flags &= 249;
		}
	}

	private static Vector3 PlaceOnNavmesh(byte flags, Vector3 positionNS, float baseOffset, in SwimState swim, in float4x4 navToWorld, float currentY, float dt)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		if ((flags & 0x10) == 0)
		{
			return float3.op_Implicit(math.transform(navToWorld, float3.op_Implicit(positionNS + Vector3.up * baseOffset)));
		}
		Vector3 result = float3.op_Implicit(math.transform(navToWorld, float3.op_Implicit(positionNS)));
		if (swim.swimming != 0)
		{
			result.y = Mathf.Max(Mathf.MoveTowards(currentY, swim.target, dt), swim.floor);
		}
		return result;
	}

	private static Quaternion RotateTowards(quaternion current, quaternion target, float maxDegreesDelta)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		float num = math.min(math.abs(math.dot(current.value, target.value)), 1f);
		if (num > 0.999999f)
		{
			return quaternion.op_Implicit(target);
		}
		float num2 = 2f * math.acos(num) * 57.29578f;
		return quaternion.op_Implicit(math.slerp(current, target, math.min(1f, maxDegreesDelta / num2)));
	}

	private unsafe static Quaternion ResolveMovement(ref AgentRow row, IntPtr query, BodyWalls* body, in SwimState swim, Quaternion current, float currentY, in float4x4 navToWorld, in StepFrame frame)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		if (row.faceInStep != 0)
		{
			row.faceInStep = 0;
			if (row.hasOverrideDirection != 0)
			{
				FaceOverride(ref row, current, in navToWorld, frame.deltaTime);
				if (body != null)
				{
					body->turnRound = default;
				}
			}
		}
		Quaternion val = (((row.flags & 0x20) != 0) ? row.rotation : current);
		if ((row.flags & 0x88) != 0)
		{
			CalculateMovement(ref row, query, body, val, in frame);
			row.worldPosition = PlaceOnNavmesh(row.flags, row.positionNS.Value, row.baseOffset, in swim, in navToWorld, currentY, frame.deltaTime);
		}
		Quaternion val2 = row.rotation;
		if (row.space != 0 && (row.flags & 0x42) == 2)
		{
			val2 = quaternion.op_Implicit(quaternion.LookRotationSafe(math.rotate(navToWorld, math.mul(quaternion.op_Implicit(val2), new float3(0f, 0f, 1f))), math.up()));
		}
		if ((row.flags & 4) != 0)
		{
			val2 = RotateTowards(quaternion.op_Implicit(val), quaternion.op_Implicit(val2), row.maxDegreesDelta);
		}
		return val2;
	}

	private static void WriteTransform(Transform target, in AgentRow row, Quaternion rotation)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		if ((row.flags & 1) != 0)
		{
			if ((row.flags & 2) != 0)
			{
				target.SetPositionAndRotation(row.worldPosition, rotation);
			}
			else
			{
				target.position = row.worldPosition;
			}
		}
		else if ((row.flags & 2) != 0)
		{
			target.rotation = rotation;
		}
	}

	private unsafe void ResolveAndWrite(ref AgentRow row, in float4x4 navToWorld)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		Transform agentTransform = AgentTransform;
		IntPtr query = (((row.flags & 0x88) != 0) ? movementQueries[0] : IntPtr.Zero);
		bool flag = (row.flags & 0x10) != 0;
		float currentY = (flag ? agentTransform.position.y : 0f);
		SwimState swim = (flag ? slotSwims[transformSlot] : default(SwimState));
		Quaternion rotation;
		fixed (BodyWalls* ptr = slotBodies)
		{
			rotation = ResolveMovement(ref row, query, ptr + transformSlot, in swim, agentTransform.rotation, currentY, in navToWorld, FrameNow);
		}
		WriteTransform(agentTransform, in row, rotation);
	}

	private bool IsBoundTo(IntPtr navmesh)
	{
		if (boundNavmesh != null && navmesh != IntPtr.Zero)
		{
			return boundNavmesh.NavMeshHandle == navmesh;
		}
		return false;
	}

	private bool LostItsNavmesh(ref AgentRow row)
	{
		if ((row.flags & 0x88) == 0 || IsBoundTo(row.navmesh))
		{
			return false;
		}
		row.flags = (byte)(((row.flags & 0x40) != 0 || row.faceInStep != 0) ? 66 : 0);
		row.space = 0;
		return true;
	}

	private static ushort ResolveSpace(RustNavMeshAgent agent)
	{
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		if (!agent.OnMovingNavmesh)
		{
			return 0;
		}
		IndependantNavmesh independantNavmesh = agent.independantNavmesh;
		for (int i = 0; i < spaceCount; i++)
		{
			if (spaceNavmeshes[i] == independantNavmesh)
			{
				return (ushort)(i + 1);
			}
		}
		if (spaceNavmeshes == null || spaceCount == spaceNavmeshes.Length)
		{
			int newSize = Mathf.NextPowerOfTwo(spaceCount + 4);
			Array.Resize(ref spaceNavmeshes, newSize);
			Array.Resize(ref spaceMatrices, newSize);
		}
		spaceNavmeshes[spaceCount] = independantNavmesh;
		spaceMatrices[spaceCount] = float4x4.op_Implicit(independantNavmesh.NavToWorldMatrix);
		return (ushort)(++spaceCount);
	}

	private static float4x4 SpaceMatrix(ushort space)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		if (space != 0)
		{
			return spaceMatrices[space - 1];
		}
		return float4x4.identity;
	}

	private static bool PrepareBatch()
	{
		bool result = false;
		spaceCount = 0;
		for (int i = 0; i < residentCount; i++)
		{
			switch (slotPending[i])
			{
			case 2:
				result = true;
				continue;
			case 0:
				continue;
			}
			ref AgentRow reference = ref rows[i];
			if ((reference.flags & 0x88) != 0 && !residentAgents[i].LostItsNavmesh(ref reference))
			{
				result = true;
				if (reference.space == ushort.MaxValue)
				{
					reference.space = ResolveSpace(residentAgents[i]);
				}
			}
		}
		return result;
	}

	private void LandOwnUpdate()
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		if (!HasPendingTransform)
		{
			return;
		}
		DiscardOwnUpdate();
		ref AgentRow reference = ref rows[transformSlot];
		if (!LostItsNavmesh(ref reference) || reference.flags != 0)
		{
			float4x4 navToWorld = float4x4.identity;
			if ((reference.flags & 0x88) != 0)
			{
				navToWorld = NavToWorldNow;
				reference.space = (ushort)(OnMovingNavmesh ? 1 : 0);
				EnsureMovementQueries(1);
			}
			ResolveAndWrite(ref reference, in navToWorld);
			LandedStep step = TakeLandedStep(this, in reference);
			ApplyMovementResult(in step);
			FinishLanding(in step);
		}
	}

	private void DiscardOwnUpdate()
	{
		if (HasPendingTransform)
		{
			slotPending[transformSlot] = 0;
		}
	}

	private static LandedStep TakeLandedStep(RustNavMeshAgent agent, in AgentRow row)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		return new LandedStep
		{
			agent = agent,
			forward = row.forward,
			worldPosition = row.worldPosition,
			moved = row.moved,
			flags = row.flags,
			adjustment = row.adjustment,
			outcome = row.outcome
		};
	}

	private void ApplyMovementResult(in LandedStep step)
	{
		_ = step.outcome & 2;
		if ((step.outcome & 4) != 0)
		{
			ReplanAfterCorridorBroke();
		}
		else if ((step.outcome & 1) != 0)
		{
			ResetPath();
		}
		else
		{
			if (step.moved < 0)
			{
				return;
			}
			if ((step.moved & 2) != 0)
			{
				steppedOffCorridor = true;
				if (repairCorridorTrails)
				{
					RowIsStale();
				}
			}
			if ((step.flags & 8) != 0)
			{
				ApplyPathFollowingResult(in step);
			}
			else if ((step.flags & 0x80) != 0)
			{
				ApplyDeltaMoveResult(in step);
			}
		}
	}

	private static bool StepsThroughDoors(in LandedStep step)
	{
		if ((step.flags & 8) == 0)
		{
			if ((step.flags & 0x80) != 0)
			{
				return step.moved > 0;
			}
			return false;
		}
		return true;
	}

	private void FinishLanding(in LandedStep step)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		if (StepsThroughDoors(in step) && canOpenDoors && NPCDoorTriggerBox.AnyNear(step.worldPosition) && HasLiveEntity)
		{
			TryOpenDoors();
		}
	}

	private void ApplyDeltaMoveResult(in LandedStep step)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		hasCachedSteeringForward = (step.flags & 0x46) == 2;
		if (hasCachedSteeringForward)
		{
			cachedSteeringForwardNS = new NavVector3(step.forward);
		}
		if (step.moved != 0)
		{
			return;
		}
		if (!boundNavmesh.IsValidPolyRef(currentPolyRef))
		{
			if (!followingPath || IsPaused || _isStopped || !CorridorCheckIsDue)
			{
				TryBindNavmesh();
				ResetPath();
			}
		}
		else if (followingPath)
		{
			ResetPath();
		}
	}

	private static void FlushTransformBatch()
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		int num = pendingTransformUpdates;
		if (num == 0)
		{
			return;
		}
		using (TimeWarning.New("RustNavMeshAgent.TransformBatch"))
		{
			try
			{
				bool flag = PrepareBatch();
				if (num < 32)
				{
					if (flag)
					{
						EnsureMovementQueries(1);
					}
					for (int i = 0; i < residentCount; i++)
					{
						if (slotPending[i] != 0 && rows[i].flags != 0)
						{
							residentAgents[i].ResolveAndWrite(ref rows[i], SpaceMatrix(rows[i].space));
						}
					}
				}
				else
				{
					if (flag)
					{
						EnsureMovementQueries(JobsUtility.ThreadIndexCount);
					}
					RunMovementTransformJob();
				}
			}
			finally
			{
				ApplyBatch();
			}
		}
	}

	private static bool LandsFromRow(ref AgentRow row)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		if ((row.outcome & 5) != 0)
		{
			return false;
		}
		if ((row.flags & 0x88) == 0)
		{
			return true;
		}
		if (row.moved <= 0 || (row.moved & 2) != 0)
		{
			return false;
		}
		if (row.opensDoors != 0 && NPCDoorTriggerBox.AnyNear(row.worldPosition))
		{
			return false;
		}
		LandPathStep(ref row);
		return true;
	}

	private static void LandPathStep(ref AgentRow row)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		row.previousPositionNS = row.positionNS;
		row.hasSteeringForward = AsByte((row.pathFlags & 1) != 0 && (row.flags & 2) != 0 && (row.flags & 0x40) == 0);
		if (row.hasSteeringForward != 0)
		{
			row.steeringForwardNS = new NavVector3(row.forward);
		}
	}

	private static void ApplyBatch()
	{
		LandedStep[] array = landedSteps;
		int num = 0;
		for (int i = 0; i < residentCount; i++)
		{
			byte b = slotPending[i];
			if (b == 0)
			{
				continue;
			}
			slotPending[i] = 0;
			if (b == 2 && LandsFromRow(ref rows[i]))
			{
				if ((rows[i].outcome & 2) == 0)
				{
				}
			}
			else
			{
				array[num++] = TakeLandedStep(residentAgents[i], in rows[i]);
			}
		}
		pendingTransformUpdates = 0;
		for (int j = 0; j < num; j++)
		{
			array[j].agent.ApplyMovementResult(in array[j]);
		}
		for (int k = 0; k < num; k++)
		{
			LandedStep step = array[k];
			array[k].agent = null;
			step.agent.FinishLanding(in step);
		}
	}

	private unsafe static void RunMovementTransformJob()
	{
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		fixed (AgentRow* ptr = rows)
		{
			fixed (byte* ptr2 = slotPending)
			{
				fixed (IntPtr* ptr3 = movementQueries)
				{
					fixed (float4x4* ptr4 = spaceMatrices)
					{
						fixed (BodyWalls* bodies = slotBodies)
						{
							fixed (SwimState* swims = slotSwims)
							{
								NativeArray<AgentRow> val = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<AgentRow>((void*)ptr, residentCount, (Allocator)1);
								NativeArray<byte> pending = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<byte>((void*)ptr2, residentCount, (Allocator)1);
								NativeArray<IntPtr> queries = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<IntPtr>((void*)ptr3, movementQueries?.Length ?? 0, (Allocator)1);
								NativeArray<float4x4> spaces = NativeArrayUnsafeUtility.ConvertExistingDataToNativeArray<float4x4>((void*)ptr4, spaceCount, (Allocator)1);
								MovementTransformJob movementTransformJob = new MovementTransformJob
								{
									rows = val,
									pending = pending,
									queries = queries,
									spaces = spaces,
									bodies = bodies,
									swims = swims,
									frame = FrameNow
								};
								TransformAccessArray val2 = movementTransforms;
								JobHandle val3 = default;
								val3 = IJobParallelForTransformExtensions.Schedule<MovementTransformJob>(movementTransformJob, val2, val3);
								val3.Complete();
							}
						}
					}
				}
			}
		}
	}

	private static void DisposeTransformBatch()
	{
		FlushTransformBatch();
		for (int i = 0; i < residentCount; i++)
		{
			RustNavMeshAgent obj = residentAgents[i];
			obj.shadowRow = rows[i];
			obj.shadowArrival = slotArrivals[i];
			obj.transformSlot = -1;
			residentAgents[i] = null;
		}
		residentCount = 0;
		if (movementTransforms.isCreated)
		{
			movementTransforms.Dispose();
		}
		DisposeMovementQueries();
		slotGeneration++;
		residentAgents = null;
		rows = null;
		slotPending = null;
		slotSwims = null;
		slotArrivals = null;
		slotBodies = null;
		landedSteps = null;
		spaceNavmeshes = null;
		spaceMatrices = null;
		spaceCount = 0;
	}

	[Conditional("DEBUG")]
	private void CheckOwnPose()
	{
	}

	[Conditional("DEBUG")]
	private void RecordOwnPose()
	{
	}

	[Conditional("DEBUG")]
	private void ForgetOwnPose()
	{
	}

	private void DropTurnRound()
	{
		if (transformSlot >= 0)
		{
			slotBodies[transformSlot].turnRound = default;
		}
	}

	private unsafe static bool GatherBodyWallsInStep(BodyWalls* body, ref AgentRow row, int navmeshEpoch, float dt)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		if (body->tileCount == 0 || !StillHoldsBodyWalls(body, in row, navmeshEpoch, dt))
		{
			Vector3 value = row.positionNS.Value;
			body->count = RecastWrapper.GetWallsAroundInJob(row.navmesh, row.polyRef, &value, BodyReach(body, 0.5f) + 0.5f, body->segments, 16, body->tiles, 12, &body->tileCount, &body->stamp, ((row.pathFlags & 0x20) != 0) ? 1 : 0);
			System.Runtime.CompilerServices.Unsafe.Write(&body->centre, new float2(value.x, value.z));
			body->navmesh = row.navmesh;
			body->tileVersion = navmeshEpoch;
		}
		if (body->count == 0)
		{
			return false;
		}
		float num = DistanceToSegment(body->centre, new float2(*body->segments, body->segments[1]), new float2(body->segments[2], body->segments[3]));
		float num2 = math.distance(new float2(row.positionNS.x, row.positionNS.z), body->centre);
		return num - num2 <= BodyReach(body, 0.5f) + row.speed.current * dt;
	}

	private unsafe void WriteBodySize(BodyWalls* body)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		Bounds bounds = cachedEntity.bounds;
		body->front = bounds.center.z + bounds.extents.z;
		body->back = bounds.extents.z - bounds.center.z;
		body->halfWidth = bounds.extents.x;
	}

	private unsafe static float BodyReach(BodyWalls* body, float lookahead)
	{
		return Mathf.Max(body->front + lookahead, body->back);
	}

	private unsafe void GatherBodyWallsInto(BodyWalls* body, NavVector3 centreNS, float lookahead)
	{
		using (TimeWarning.New("RustNavMeshAgent.GatherBodyWalls"))
		{
			WriteBodySize(body);
			GatherWallsInto(body, centreNS, BodyReach(body, lookahead) + 0.5f);
		}
	}

	private unsafe void GatherWallsInto(BodyWalls* body, NavVector3 centreNS, float radius)
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		body->count = boundNavmesh.GetWallsAround(currentPolyRef, centreNS, radius, body->segments, 16, body->tiles, 12, out body->tileCount, out body->stamp, npcDoorsWillOpen);
		System.Runtime.CompilerServices.Unsafe.Write(&body->centre, new float2(centreNS.x, centreNS.z));
		body->navmesh = boundNavmesh.NavMeshHandle;
		body->tileVersion = RustNavmesh.ChangeEpoch;
	}

	public unsafe bool BoxInsideWalls(Bounds box, Vector3 positionWS, Vector3 forwardWS)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		if (!BodyWallsKnown)
		{
			return true;
		}
		NavVector3 centreNS = WorldToNavSpace(positionWS);
		NavVector3 navVector = WorldToNavDirection(forwardWS);
		float radius = math.length(new float2(math.max(0f - box.min.x, box.max.x), math.max(0f - box.min.z, box.max.z)));
		BodyWalls bodyWalls = default;
		GatherWallsInto(&bodyWalls, centreNS, radius);
		if (bodyWalls.count == 0)
		{
			return true;
		}
		float2 val = new float2(centreNS.x, centreNS.z);
		return BoxPastWalls(&bodyWalls, OffTheWalls(&bodyWalls, val), val, math.normalizesafe(new float2(navVector.x, navVector.z), default(float2)), box, 0.02f) <= 0.02f;
	}

	private unsafe static float BoxPastWalls(BodyWalls* body, float2 inside, float2 pivot, float2 heading, Bounds box, float limit)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		float2 val = new float2(heading.y, 0f - heading.x);
		int num = math.max(1, (int)math.ceil(box.size.x / 0.1f));
		int num2 = math.max(1, (int)math.ceil(box.size.z / 0.1f));
		int num3 = 2 * (num + num2);
		float num4 = 0f;
		for (int i = 0; i < num3; i++)
		{
			float2 val2 = BoxOutlinePoint(box, i, num, num2);
			float2 point = pivot + val * val2.x + heading * val2.y;
			float* ptr = body->segments;
			int num5 = 0;
			while (num5 < body->count)
			{
				num4 = math.max(num4, PastWall(inside, point, new float2(*ptr, ptr[1]), new float2(ptr[2], ptr[3])) - ptr[4]);
				num5++;
				ptr += 5;
			}
			if (num4 > limit)
			{
				return num4;
			}
		}
		return num4;
	}

	private static float2 BoxOutlinePoint(Bounds box, int k, int across, int along)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		Vector3 min = box.min;
		Vector3 max = box.max;
		if (k < across)
		{
			return new float2(math.lerp(min.x, max.x, (float)k / (float)across), max.z);
		}
		k -= across;
		if (k < along)
		{
			return new float2(max.x, math.lerp(max.z, min.z, (float)k / (float)along));
		}
		k -= along;
		if (k < across)
		{
			return new float2(math.lerp(max.x, min.x, (float)k / (float)across), min.z);
		}
		k -= across;
		return new float2(min.x, math.lerp(min.z, max.z, (float)k / (float)along));
	}

	public unsafe bool CanPlayTurnInPlace(RootMotionData turn, float rootBoneLocalZOffset)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01af: Unknown result type (might be due to invalid IL or missing references)
		//IL_020e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0210: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		if (turn == null || turn.yRotationCurve == null || (Object)(object)turn.inPlaceAnimation == (Object)null || !BodyWallsKnown)
		{
			return true;
		}
		NavVector3 centreNS = WorldToNavSpace(AgentTransform.position);
		float2 val = new float2(centreNS.x, centreNS.z);
		BodyWalls bodyWalls = default;
		GatherBodyWallsInto(&bodyWalls, centreNS, 0f);
		if (bodyWalls.tileCount == 0)
		{
			return !RecastWrapper.WallsAroundAvailable;
		}
		NavVector3 navVector = WorldToNavDirection(AgentTransform.forward);
		float2 val2 = OffTheWalls(&bodyWalls, val);
		float num = math.max(BodyReachPastWalls(&bodyWalls, val2, val, math.normalizesafe(new float2(navVector.x, navVector.z), default(float2)), 0f, float.MaxValue), 0.02f);
		RootMotionPlayer.PlayServerState playServerState = RootMotionPlayer.PlayServerState.TakeFromPool(turn, AgentTransform);
		try
		{
			Vector3 location = AgentTransform.position;
			Quaternion rotation = AgentTransform.rotation;
			float deltaTime = (turn.inPlaceAnimation.length - 0.25f) / 16f;
			playServerState.Step(deltaTime, ref location, ref rotation, rootBoneLocalZOffset);
			for (int i = 1; i <= 16; i++)
			{
				playServerState.Step(deltaTime, ref location, ref rotation, rootBoneLocalZOffset);
				NavVector3 centreNS2 = WorldToNavSpace(location);
				NavVector3 navVector2 = WorldToNavDirection(rotation * Vector3.forward);
				float2 val3 = new float2(centreNS2.x, centreNS2.z);
				if (math.distancesq(val3, bodyWalls.centre) > 0.25f)
				{
					GatherBodyWallsInto(&bodyWalls, centreNS2, 0f);
					if (bodyWalls.tileCount == 0)
					{
						return false;
					}
					val2 = OffTheWalls(&bodyWalls, val);
				}
				float2 val4 = OffTheWalls(&bodyWalls, val3);
				if (CrossesAnyWall(&bodyWalls, val2, val4))
				{
					return false;
				}
				if (BodyReachPastWalls(&bodyWalls, val4, val3, math.normalizesafe(new float2(navVector2.x, navVector2.z), default(float2)), 0f, num) > num)
				{
					return false;
				}
				val = val3;
				val2 = val4;
			}
			return true;
		}
		finally
		{
			Pool.Free<RootMotionPlayer.PlayServerState>(ref playServerState);
		}
	}

	private unsafe static bool CrossesAnyWall(BodyWalls* body, float2 from, float2 to)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		float* ptr = body->segments;
		int num = 0;
		while (num < body->count)
		{
			if (Crosses(from, to, new float2(*ptr, ptr[1]), new float2(ptr[2], ptr[3])))
			{
				return true;
			}
			num++;
			ptr += 5;
		}
		return false;
	}

	private unsafe static float2 OffTheWalls(BodyWalls* body, float2 point)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		float2 val = float2.zero;
		float* ptr = body->segments;
		int num = 0;
		while (num < body->count)
		{
			float2 val2 = new float2(*ptr, ptr[1]);
			float2 val3 = new float2(ptr[2], ptr[3]);
			if (DistanceToSegment(point, val2, val3) <= 0.01f)
			{
				val += math.normalizesafe(new float2(val3.y - val2.y, val2.x - val3.x), default(float2));
			}
			num++;
			ptr += 5;
		}
		return point + math.normalizesafe(val, default(float2)) * 0.01f;
	}

	private unsafe static bool StillHoldsBodyWalls(BodyWalls* body, in AgentRow row, int navmeshEpoch, float dt)
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		if (body->navmesh != row.navmesh)
		{
			return false;
		}
		float num = math.max(0f, 0.5f - row.speed.current * dt);
		if (math.distancesq(new float2(row.positionNS.x, row.positionNS.z), body->centre) > num * num)
		{
			return false;
		}
		if (body->tileVersion == navmeshEpoch)
		{
			return true;
		}
		if (RecastWrapper.TileStampsUnchangedSinceInJob(row.navmesh, body->tiles, body->tileCount, body->stamp) == 0)
		{
			return false;
		}
		body->tileVersion = navmeshEpoch;
		return true;
	}

	private unsafe static bool KeepBodyOffWalls(BodyWalls* body, ref AgentRow row, ref Vector3 delta, Vector3 forward, Vector3 toWaypoint, float dt)
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_0205: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_0305: Unknown result type (might be due to invalid IL or missing references)
		float num = math.sqrt(delta.x * delta.x + delta.z * delta.z);
		if (num < 0.0001f)
		{
			return false;
		}
		float2 val = new float2(row.positionNS.x, row.positionNS.z);
		float2 inside = OffTheWalls(body, val);
		float2 val2 = new float2(delta.x, delta.z) / num;
		float lookahead = math.min(row.speed.current * 0.3f, 0.5f);
		if (StepClear(body, inside, val, val2, num, lookahead))
		{
			return false;
		}
		float2 val3 = math.normalizesafe(new float2(forward.x, forward.z), default(float2));
		float num2 = math.atan2(val3.x * val2.y - val3.y * val2.x, math.dot(val3, val2));
		for (int num3 = 2; num3 <= 8; num3 *= 2)
		{
			float2 val4 = RotateFlat(val3, num2 / (float)num3);
			if (StepClear(body, inside, val, val4, num, lookahead, 0.04f))
			{
				delta = new Vector3(val4.x * num, delta.y, val4.y * num);
				return true;
			}
		}
		float num4 = math.atan2(val2.x * toWaypoint.z - val2.y * toWaypoint.x, val2.x * toWaypoint.x + val2.y * toWaypoint.z);
		float num5 = ((num4 >= 0f) ? 1f : (-1f));
		float num6 = math.max(num / 0.75f, math.radians(90f) * dt);
		float radians = math.clamp(num4, 0f - num6, num6);
		float num7 = 0.1f;
		int num8 = 0;
		while (num8 < 5)
		{
			float num9 = math.radians(BodySearchDegrees(num8));
			if (StepClear(body, inside, val, RotateFlat(val2, num9 * num5), num, lookahead))
			{
				radians = num5 * math.min(num9, num6);
			}
			else
			{
				if (!StepClear(body, inside, val, RotateFlat(val2, (0f - num9) * num5), num, lookahead))
				{
					num8++;
					continue;
				}
				radians = (0f - num5) * num6;
			}
			num7 = math.clamp(num6 / num9, 0.25f, 1f);
			break;
		}
		float num10 = ((num7 < 1f) ? math.min(row.speed.current, row.speed.desired * num7) : row.speed.current);
		float num11 = ((row.speed.current > 0f) ? (num10 / row.speed.current) : 1f);
		float2 val5 = RotateFlat(val2, radians) * (num * num11);
		row.speed.current = num10;
		row.velocityNS = new NavVector3(row.velocityNS.Value * num11);
		delta = new Vector3(val5.x, delta.y, val5.y);
		return true;
	}

	private static float BodySearchDegrees(int i)
	{
		return i switch
		{
			0 => 20f, 
			1 => 40f, 
			2 => 70f, 
			3 => 100f, 
			_ => 135f, 
		};
	}

	private unsafe static bool TurnRoundWhereTheBodyFits(BodyWalls* body, ref TurnRound turn, ref AgentRow row, ref Vector3 delta, Vector3 forward, Vector3 toWaypoint, float radius, float dt)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		if (body == null && turn.side == 0f)
		{
			return false;
		}
		float2 facing = math.normalizesafe(new float2(forward.x, forward.z), default(float2));
		float2 val = new float2(toWaypoint.x, toWaypoint.z);
		float num = math.length(new float2(delta.x, delta.z));
		if (turn.side == 0f)
		{
			if (!NeedsTurnRound(facing, val, radius))
			{
				return false;
			}
			if (!PickTurnRound(body, new float2(row.positionNS.x, row.positionNS.z), facing, val, radius, out turn))
			{
				if (math.dot(facing, val) < 0f)
				{
					delta = new Vector3(facing.x * num, delta.y, facing.y * num);
				}
				return false;
			}
		}
		bool flag = turn.share < 1f;
		float num2 = (flag ? math.min(row.speed.current, row.speed.desired * turn.share) : row.speed.current);
		if (!TurnRoundStep(ref turn, ref facing, val, num2 * dt / radius))
		{
			return false;
		}
		if (flag)
		{
			row.velocityNS *= ((row.speed.current > 0f) ? (num2 / row.speed.current) : 1f);
			row.speed.current = num2;
			num = num2 * dt;
		}
		delta = new Vector3(facing.x * num, delta.y, facing.y * num);
		return flag;
	}

	private static bool TurnRoundStep(ref TurnRound turn, ref float2 facing, float2 towards, float steeringAngle)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		float side = turn.side;
		float num = AngleRound(facing, towards, side);
		if (math.dot(facing, towards) > 0f && num > MathF.PI)
		{
			turn = default;
			return false;
		}
		float num2 = math.min(math.min(steeringAngle / turn.share, num), turn.left);
		turn.left -= num2;
		if (num2 >= num || turn.left <= 0f)
		{
			turn = default;
		}
		facing = RotateFlat(facing, side * num2);
		return true;
	}

	private static bool TurnRoundStep(ref TurnRound turn, ref Vector3 facing, Vector3 towards, float steeringAngle)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		if (turn.side == 0f)
		{
			return false;
		}
		float2 facing2 = math.normalizesafe(new float2(facing.x, facing.z), default(float2));
		if (!TurnRoundStep(ref turn, ref facing2, new float2(towards.x, towards.z), steeringAngle))
		{
			return false;
		}
		facing = new Vector3(facing2.x, 0f, facing2.y);
		return true;
	}

	private unsafe bool TurnRoundAt(Vector3 positionNS, Vector3 forwardNS, Vector3 targetNS, float radius, out TurnRound turn)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		turn = default;
		if (!BodyWallsKnown)
		{
			return true;
		}
		float2 facing = math.normalizesafe(new float2(forwardNS.x, forwardNS.z), default(float2));
		float2 toTarget = new float2(targetNS.x - positionNS.x, targetNS.z - positionNS.z);
		if (!NeedsTurnRound(facing, toTarget, radius))
		{
			return true;
		}
		BodyWalls bodyWalls = default;
		GatherBodyWallsInto(&bodyWalls, new NavVector3(positionNS), 0.5f);
		if (bodyWalls.count != 0)
		{
			return PickTurnRound(&bodyWalls, new float2(positionNS.x, positionNS.z), facing, toTarget, radius, out turn);
		}
		return true;
	}

	private unsafe static bool PickTurnRound(BodyWalls* body, float2 start, float2 facing, float2 toTarget, float radius, out TurnRound turn)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		float num = SideOf(facing, toTarget);
		float num2 = AngleRound(facing, toTarget, num);
		float2 inside = OffTheWalls(body, start);
		float num3 = math.max(FrontReachPastWalls(body, inside, start, facing, float.MaxValue), 0.02f) + 0.04f;
		float num4 = math.max(BodyReachPastWalls(body, inside, start, facing, 0f, float.MaxValue), 0.02f) + 0.04f;
		int num5 = ((!(math.dot(facing, toTarget) < 0f)) ? 1 : 2);
		for (int i = 0; i < num5; i++)
		{
			bool flag = i == 1;
			float side = (flag ? (0f - num) : num);
			float num6 = (flag ? (MathF.PI * 2f - num2) : num2);
			for (float num7 = 1f; num7 >= 0.25f; num7 *= 0.5f)
			{
				if (flag || !OutOfReach(facing, toTarget, radius * num7))
				{
					bool flag2 = num7 < 1f;
					if (TurnRoundFits(body, inside, start, facing, side, radius * num7, num6, flag2, flag2 ? num4 : num3))
					{
						turn = new TurnRound
						{
							side = side,
							share = num7,
							left = num6
						};
						return true;
					}
				}
			}
		}
		turn = default;
		return false;
	}

	private static bool NeedsTurnRound(float2 facing, float2 toTarget, float radius)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		if (!(math.dot(facing, toTarget) < 0f))
		{
			return OutOfReach(facing, toTarget, radius);
		}
		return true;
	}

	private static float SideOf(float2 facing, float2 toTarget)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		if (!(facing.x * toTarget.y - facing.y * toTarget.x >= 0f))
		{
			return -1f;
		}
		return 1f;
	}

	private static bool OutOfReach(float2 facing, float2 toTarget, float radius)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		return math.distancesq(toTarget, new float2(0f - facing.y, facing.x) * (SideOf(facing, toTarget) * radius)) < radius * radius;
	}

	private static float AngleRound(float2 from, float2 to, float side)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		float num = side * math.atan2(from.x * to.y - from.y * to.x, math.dot(from, to));
		if (!(num < 0f))
		{
			return num;
		}
		return num + MathF.PI * 2f;
	}

	private unsafe static bool TurnRoundFits(BodyWalls* body, float2 inside, float2 start, float2 facing, float side, float radius, float radians, bool wholeBody, float allowed)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		float2 val = start + new float2(0f - facing.y, facing.x) * (side * radius);
		int num = (int)math.ceil(radians / math.radians(15f) - 0.001f);
		for (int i = 1; i <= num; i++)
		{
			float radians2 = side * radians * (float)i / (float)num;
			float2 pivot = val + RotateFlat(start - val, radians2);
			float2 heading = RotateFlat(facing, radians2);
			if ((wholeBody ? BodyReachPastWalls(body, inside, pivot, heading, 0f, allowed) : FrontReachPastWalls(body, inside, pivot, heading, allowed)) > allowed)
			{
				return false;
			}
		}
		return true;
	}

	private unsafe static bool StepClear(BodyWalls* body, float2 inside, float2 start, float2 direction, float length, float lookahead, float clearance = 0.02f)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		return BodyReachPastWalls(body, inside, start + direction * length, direction, lookahead, clearance) <= clearance;
	}

	private unsafe static float BodyReachPastWalls(BodyWalls* body, float2 inside, float2 pivot, float2 heading, float lookahead, float limit)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		return SpineReachPastWalls(body, inside, pivot + heading * (body->front - body->halfWidth + lookahead), pivot - heading * (body->back - body->halfWidth), limit);
	}

	private unsafe static float FrontReachPastWalls(BodyWalls* body, float2 inside, float2 pivot, float2 heading, float limit)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		return SpineReachPastWalls(body, inside, pivot + heading * (body->front - body->halfWidth), pivot, limit);
	}

	private unsafe static float SpineReachPastWalls(BodyWalls* body, float2 inside, float2 nose, float2 tail, float limit)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		float num = 0f;
		float* ptr = body->segments;
		for (int i = 0; i < body->count; i++, ptr += 5)
		{
			float2 a = new float2(*ptr, ptr[1]);
			float2 b = new float2(ptr[2], ptr[3]);
			float num2 = body->halfWidth - ptr[4];
			float num3 = math.max(PastWall(inside, nose, a, b), PastWall(inside, tail, a, b));
			if (num3 < 0f)
			{
				if (num2 <= num)
				{
					continue;
				}
				num3 = 0f - SegmentGap(tail, nose, a, b);
			}
			num = math.max(num, num3 + num2);
			if (num > limit)
			{
				return num;
			}
		}
		return num;
	}

	private static float PastWall(float2 inside, float2 point, float2 a, float2 b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		if (!Crosses(inside, point, a, b))
		{
			return -1f;
		}
		return DistanceToSegment(point, a, b);
	}

	private static float SegmentGap(float2 p, float2 q, float2 a, float2 b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		return math.sqrt(math.min(math.min(DistanceSqToSegment(p, a, b), DistanceSqToSegment(q, a, b)), math.min(DistanceSqToSegment(a, p, q), DistanceSqToSegment(b, p, q))));
	}

	private static bool Crosses(float2 p, float2 q, float2 a, float2 b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		float2 val = q - p;
		float2 val2 = b - a;
		float num = val.x * val2.y - val.y * val2.x;
		if (math.abs(num) < 1E-07f)
		{
			return false;
		}
		float2 val3 = a - p;
		float num2 = (val3.x * val2.y - val3.y * val2.x) / num;
		float num3 = (val3.x * val.y - val3.y * val.x) / num;
		if (num2 >= 0f && num2 <= 1f && num3 >= 0f)
		{
			return num3 <= 1f;
		}
		return false;
	}

	private static float DistanceToSegment(float2 point, float2 a, float2 b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return math.sqrt(DistanceSqToSegment(point, a, b));
	}

	private static float DistanceSqToSegment(float2 point, float2 a, float2 b)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		float2 val = b - a;
		float num = math.lengthsq(val);
		float num2 = ((num > 1E-07f) ? math.saturate(math.dot(point - a, val) / num) : 0f);
		return math.distancesq(point, a + val * num2);
	}

	private static float2 RotateFlat(float2 direction, float radians)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		float num = default;
		float num2 = default;
		math.sincos(radians, ref num, ref num2);
		return new float2(direction.x * num2 - direction.y * num, direction.x * num + direction.y * num2);
	}

	public RustNavMeshAgent()
	{
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
	}
}
