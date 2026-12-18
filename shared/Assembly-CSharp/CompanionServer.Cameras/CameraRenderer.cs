using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Facepunch;
using Network;
using ProtoBuf;
using Rust.Ai.Gen2;
using UnityEngine;

namespace CompanionServer.Cameras;

public class CameraRenderer : IPooled
{
	private struct VisibleEntityState
	{
		public BaseEntity Entity;

		public int LastSeenRender;

		public VisibleEntity Sent;

		public Quaternion SentRotation;
	}

	private struct ProbeResult
	{
		public BaseEntity Entity;

		public bool Hit;

		public EntityId ColliderId;
	}

	private readonly Dictionary<BasePlayer, int> _rayPlayers = new Dictionary<BasePlayer, int>();

	private ulong? _cachedViewerSteamId;

	private BasePlayer _cachedViewer;

	[ServerVar(Help = "(Generated) When enabled, the companion server camera rendering system is active and processes camera render requests from the companion app")]
	public static bool enabled = true;

	[ServerVar(Help = "(Generated) Per-frame CPU budget in milliseconds for completing pending companion server camera renders")]
	public static float completionFrameBudgetMs = 5f;

	[ServerVar(Help = "(Generated) Maximum number of camera render tasks that can complete per frame for companion server cameras")]
	public static int maxRendersPerFrame = 25;

	[ServerVar(Help = "(Generated) Maximum number of raycasts per frame used for companion server camera depth sampling")]
	public static int maxRaysPerFrame = 100000;

	[ServerVar(Help = "(Generated) Width in pixels of the companion server camera render output; default 320")]
	public static int width = 320;

	[ServerVar(Help = "(Generated) Height in pixels of the companion server camera render output; default 180")]
	public static int height = 180;

	[ServerVar(Help = "(Generated) Vertical field of view in degrees for companion server camera renders; default 65")]
	public static float verticalFov = 65f;

	[ServerVar(Help = "(Generated) Near clipping plane distance for companion server camera renders; 0 = use default")]
	public static float nearPlane = 0f;

	[ServerVar(Help = "(Generated) Far clipping plane distance in metres for companion server camera renders; default 250")]
	public static float farPlane = 250f;

	[ServerVar(Help = "(Generated) Physics layer mask used for raycasting in companion server camera depth sampling; defaults to solid, water, and player movement layers")]
	public static int layerMask = 1218656529;

	[ServerVar(Help = "(Generated) Interval in seconds between successive companion server camera render dispatches; default 0.05s (20 Hz)")]
	public static float renderInterval = 0.05f;

	[ServerVar(Help = "(Generated) Number of raycast samples taken per companion server camera render pass for depth reconstruction")]
	public static int samplesPerRender = 3000;

	[ServerVar(Help = "Most a companion server camera's rays are moved within their pixel, per axis in pixels, so a still camera's samples scatter instead of forming a grid; 0 disables")]
	public static float rayJitter = 0.5f;

	[ServerVar(Help = "(Generated) Maximum age in frames for a known collider entity entry in the companion server camera cache before it is evicted")]
	public static int entityMaxAge = 5;

	[ServerVar(Help = "Maximum distance in metres at which a companion server camera shows players, in its ray data and its entity view alike")]
	public static int playerMaxDistance = 30;

	[ServerVar(Help = "(Generated) Maximum distance in metres at which player name labels are included in companion server camera render output")]
	public static int playerNameMaxDistance = 10;

	[ServerVar(Help = "Enable developer-specific permissions for camera access (less restricted)")]
	public static bool developerPermissions = true;

	public const uint RayViewVersion = 1u;

	public const uint EntityViewVersion = 2u;

	[ServerVar(Help = "Newest companion server camera view sent to the app: 1 for ray data and trees (AppCameraRays, AppTreeCells), 2 for those plus the entities the rays hit (AppCameraView, premium subscribers only); apps that can't draw it get the newest they can")]
	public static int version = 2;

	[ServerVar(Help = "Radius in metres around a companion server camera within which the app is sent every tree, so it can draw them whether or not rays hit them; 0 sends none")]
	public static float treeRadius = 500f;

	[ServerVar(Help = "Renders an entity stays visible to a companion server camera after its rays last hit it; the default camera's rays cover every pixel about every 20 renders")]
	public static int entityRetentionRenders = 40;

	[ServerVar(Help = "Seconds between companion server camera broadcasts that list every visible entity, besides the one when an app starts viewing")]
	public static float allEntitiesInterval = 10f;

	[ServerVar(Help = "Most new colliders a companion server camera render looks up the entity of, the most hit first, leaving the rest for later renders; 0 looks up every one")]
	public static int maxEntityLookups = 0;

	[ServerVar(Help = "Most rays a companion server camera render casts at points inside entities its other rays miss (small ones, or ones whose colliders are on layers rays skip), keeping them visible while nothing is in the way; 0 disables")]
	public static int maxProbes = 0;

	[ServerVar(Help = "Radius in metres around a companion server camera to look for entities its rays can't hit well (colliders mostly on layers rays skip, such as a tin can alarm's), which probes (maxProbes) then find; 0 disables")]
	public static float probeRadius = 0f;

	private const int MaxCachedColliderEntities = 8192;

	private const int PlayerLayerMask = 131072;

	private const float PlayerRayMargin = 2f;

	private const float PositionTolerance = 0.01f;

	private const float RotationTolerance = 0.5f;

	private const float ValueTolerance = 0.001f;

	private const float CropStep = 0.05f;

	private const int ProbeSearchInterval = 10;

	private static readonly Vector3[] ProbeOffsets = new Vector3[5]
	{
		Vector3.zero,
		new Vector3(0.5f, 0.5f, 0.5f),
		new Vector3(-0.5f, 0.5f, -0.5f),
		new Vector3(0.5f, -0.5f, -0.5f),
		new Vector3(-0.5f, -0.5f, 0.5f)
	};

	private static readonly Dictionary<uint, bool> _hidesFromRays = new Dictionary<uint, bool>();

	private static readonly BaseEntity[] _probeSearchResults = new BaseEntity[512];

	private static readonly Func<BaseEntity, bool> HidesFromRaysFilter = (BaseEntity ent) => !(ent is BasePlayer) && HidesFromRays(ent);

	private readonly Dictionary<EntityId, (byte MaterialIndex, int Age)> _knownColliders = new Dictionary<EntityId, (byte, int)>();

	private readonly Dictionary<EntityId, (BaseEntity Entity, int LastHitRender)> _colliderEntities = new Dictionary<EntityId, (BaseEntity, int)>();

	private readonly Dictionary<NetworkableId, VisibleEntityState> _visibleEntities = new Dictionary<NetworkableId, VisibleEntityState>();

	private readonly HashSet<Connection> _sentEntityViewers = new HashSet<Connection>();

	private readonly List<BaseEntity> _probeEntities = new List<BaseEntity>();

	private readonly List<Vector3> _probeTargets = new List<Vector3>();

	private int _renderCount;

	private double _lastAllEntitiesTimestamp;

	private double _lastRenderTimestamp;

	private float _fieldOfView;

	private Matrix4x4 _renderTransform;

	private Quaternion _renderRotation;

	private double _renderTime;

	private Rigidbody _body;

	private Transform _bodyParent;

	private bool _bodyFound;

	private int _sampleOffset;

	private int _nextSampleOffset;

	private uint _jitterSeed;

	private int _sampleCount;

	private CameraRenderTask _task;

	private static readonly RNGCryptoServiceProvider _keySource = new RNGCryptoServiceProvider();

	private static readonly byte[] _keyBytes = new byte[16];

	private ulong _entityIdKey0;

	private ulong _entityIdKey1;

	public CameraRendererState state;

	public IRemoteControllable rc;

	public BaseEntity entity;

	private static readonly Comparison<(EntityId Id, int Age)> ByAgeDescending = ((EntityId Id, int Age) a, (EntityId Id, int Age) b) => b.Age.CompareTo(a.Age);

	private static readonly Comparison<(EntityId Id, int LastHitRender)> ByLastHitRender = ((EntityId Id, int LastHitRender) a, (EntityId Id, int LastHitRender) b) => a.LastHitRender.CompareTo(b.LastHitRender);

	private const string MannequinSkinSets = "assets/content/player/clothing/skin/player.skinset.mannequin.asset";

	private static List<uint> _mannequinBodyParts;

	private static uint _mannequinSkinSet;

	private const string MaleSkinSets = "assets/content/player/clothing/skin/player.skinset.male.asset";

	private const string FemaleSkinSets = "assets/content/player/clothing/skin/player.skinset.female.asset";

	private static SkinSetCollection _maleSkinSets;

	private static SkinSetCollection _femaleSkinSets;

	private static readonly Dictionary<ulong, (uint[] Parts, uint SkinSet, bool Female)> _bodyParts = new Dictionary<ulong, (uint[], uint, bool)>();

	private const int MaxCachedBodyParts = 1024;

	private static readonly Dictionary<(int, bool), Wearable.PartRandomizer[]> _randomParts = new Dictionary<(int, bool), Wearable.PartRandomizer[]>();

	private static readonly List<Transform> PivotTransforms = new List<Transform>();

	private static readonly List<Quaternion> PivotRotations = new List<Quaternion>();

	private static readonly List<float> Values = new List<float>();

	private static float SampleJitter => Mathf.Clamp(rayJitter, 0f, 0.5f);

	private void ResetRays()
	{
		_rayPlayers.Clear();
		_cachedViewerSteamId = null;
		_cachedViewer = null;
	}

	private void BroadcastRays(List<Connection> viewers, List<BasePlayer> seenPlayers, byte[] dataBuffer, int dataBufferLength, int sampleCount)
	{
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0216: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_022e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_0316: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		//IL_031d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_0339: Unknown result type (might be due to invalid IL or missing references)
		//IL_033e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0342: Unknown result type (might be due to invalid IL or missing references)
		//IL_0347: Unknown result type (might be due to invalid IL or missing references)
		foreach (BasePlayer seenPlayer in seenPlayers)
		{
			_rayPlayers[seenPlayer] = _renderCount;
		}
		ulong num = rc.ControllingViewerId?.SteamId ?? 0;
		if (num == 0L)
		{
			_cachedViewerSteamId = null;
			_cachedViewer = null;
		}
		else if (num != _cachedViewerSteamId)
		{
			_cachedViewerSteamId = num;
			_cachedViewer = BasePlayer.FindByID(num) ?? BasePlayer.FindSleeping(num);
		}
		float distance = (_cachedViewer.IsValid() ? Mathf.Clamp01(Vector3.Distance(((Component)_cachedViewer).transform.position, ((Component)entity).transform.position) / rc.MaxRange) : 0f);
		Matrix4x4 renderTransform = _renderTransform;
		Vector3 position = renderTransform.GetPosition();
		Quaternion rotation = renderTransform.rotation;
		Matrix4x4 inverse = renderTransform.inverse;
		AppBroadcast val = Pool.Get<AppBroadcast>();
		try
		{
			val.cameraRays = Pool.Get<AppCameraRays>();
			val.cameraRays.verticalFov = _fieldOfView;
			val.cameraRays.sampleOffset = _sampleOffset;
			val.cameraRays.rayData = new ArraySegment<byte>(dataBuffer, 0, dataBufferLength);
			val.cameraRays.sampleCount = sampleCount;
			val.cameraRays.sampleJitter = SampleJitter;
			val.cameraRays.jitterSeed = _jitterSeed;
			val.cameraRays.distance = distance;
			val.cameraRays.entities = Pool.Get<List<Entity>>();
			val.cameraRays.timeOfDay = (((Object)(object)TOD_Sky.Instance != (Object)null) ? TOD_Sky.Instance.LerpValue : 1f);
			val.cameraRays.cameraPosition = position;
			val.cameraRays.cameraRotation = _renderRotation.eulerAngles * (MathF.PI / 180f);
			val.cameraRays.sampleRotation = rotation.eulerAngles * (MathF.PI / 180f);
			val.cameraRays.time = _renderTime;
			List<BasePlayer> list = Pool.Get<List<BasePlayer>>();
			foreach (var (basePlayer2, num3) in _rayPlayers)
			{
				if (!basePlayer2.IsValid() || _renderCount - num3 > entityMaxAge)
				{
					list.Add(basePlayer2);
					continue;
				}
				Vector3 position2 = ((Component)basePlayer2).transform.position;
				float num4 = Vector3.Distance(position2, position);
				if (!(num4 > (float)playerMaxDistance))
				{
					Entity val2 = Pool.Get<Entity>();
					val2.type = (EntityType)2;
					val2.entityId = ObscureEntityId(basePlayer2.net.ID);
					val2.position = inverse.MultiplyPoint3x4(position2);
					Quaternion val3 = Quaternion.Inverse(((Component)basePlayer2).transform.rotation) * rotation;
					val2.rotation = val3.eulerAngles * (MathF.PI / 180f);
					Bounds colliderBounds = basePlayer2.GetColliderBounds();
					val2.size = colliderBounds.size;
					val2.name = ((num4 <= (float)playerNameMaxDistance) ? basePlayer2.displayName : null);
					val.cameraRays.entities.Add(val2);
				}
			}
			foreach (BasePlayer item in list)
			{
				_rayPlayers.Remove(item);
			}
			Pool.FreeUnmanaged<BasePlayer>(ref list);
			val.cameraRays.entities.Sort((Entity x, Entity y) => x.entityId.Value.CompareTo(y.entityId.Value));
			Server.Broadcast(viewers, val);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public CameraRenderer()
	{
		Reset();
	}

	public void EnterPool()
	{
		Reset();
	}

	public void LeavePool()
	{
	}

	public void Reset()
	{
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		_knownColliders.Clear();
		ResetRays();
		_colliderEntities.Clear();
		ForgetVisibleEntities();
		_probeEntities.Clear();
		_probeTargets.Clear();
		_renderCount = 0;
		_lastRenderTimestamp = 0.0;
		_fieldOfView = 0f;
		_renderTransform = Matrix4x4.identity;
		_renderRotation = Quaternion.identity;
		_renderTime = 0.0;
		_body = null;
		_bodyParent = null;
		_bodyFound = false;
		_sampleOffset = 0;
		_nextSampleOffset = 0;
		_jitterSeed = 0u;
		_sampleCount = 0;
		if (_task != null)
		{
			CameraRendererManager instance = SingletonComponent<CameraRendererManager>.Instance;
			if ((Object)(object)instance != (Object)null)
			{
				instance.ReturnTask(ref _task);
			}
		}
		state = CameraRendererState.Invalid;
		rc = null;
		entity = null;
	}

	public void Init(IRemoteControllable remoteControllable)
	{
		if (remoteControllable == null)
		{
			throw new ArgumentNullException("remoteControllable");
		}
		rc = remoteControllable;
		entity = remoteControllable.GetEnt();
		if ((Object)(object)entity == (Object)null || !entity.IsValid())
		{
			throw new ArgumentException("RemoteControllable's entity is null or invalid", "rc");
		}
		_keySource.GetBytes(_keyBytes);
		_entityIdKey0 = BinaryPrimitives.ReadUInt64LittleEndian(_keyBytes);
		_entityIdKey1 = BinaryPrimitives.ReadUInt64LittleEndian(_keyBytes.AsSpan(8));
		state = CameraRendererState.WaitingToRender;
	}

	public bool CanRender()
	{
		if (state != CameraRendererState.WaitingToRender)
		{
			return false;
		}
		if (TimeEx.realtimeSinceStartup - _lastRenderTimestamp < (double)renderInterval)
		{
			return false;
		}
		return true;
	}

	public void Render(int maxSampleCount)
	{
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		CameraRendererManager instance = SingletonComponent<CameraRendererManager>.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			state = CameraRendererState.Invalid;
			return;
		}
		if (state != CameraRendererState.WaitingToRender)
		{
			throw new InvalidOperationException($"CameraRenderer cannot render in state {state}");
		}
		if (ObjectEx.IsUnityNull(rc) || !entity.IsValid())
		{
			state = CameraRendererState.Invalid;
			return;
		}
		if ((Object)(object)rc.GetEyes() == (Object)null)
		{
			state = CameraRendererState.Invalid;
			return;
		}
		if (_task != null)
		{
			Debug.LogError((object)"CameraRenderer: Trying to render but a task is already allocated?", (Object)(object)entity);
			instance.ReturnTask(ref _task);
		}
		Matrix4x4 cameraTransform = rc.GetEyesMatrix();
		_fieldOfView = verticalFov / Mathf.Clamp(rc.GetFovScale(), 1f, 8f);
		_renderRotation = cameraTransform.rotation;
		_renderTime = PoseTime(CameraBody());
		_jitterSeed = (uint)Random.Range(int.MinValue, int.MaxValue);
		_renderTransform = cameraTransform;
		_sampleCount = Mathf.Clamp(samplesPerRender, 1, Mathf.Min(new int[3]
		{
			width * height,
			maxSampleCount,
			8192
		}));
		ChooseProbes(in cameraTransform);
		_task = instance.BorrowTask();
		float playerDistance = Mathf.Min((float)playerMaxDistance + 2f, farPlane);
		_nextSampleOffset = _task.Start(width, height, _fieldOfView, nearPlane, farPlane, layerMask & -131073, layerMask & 0x20000, playerDistance, in cameraTransform, _sampleCount, _sampleOffset, SampleJitter, _jitterSeed, _knownColliders, _probeTargets);
		state = CameraRendererState.Rendering;
	}

	public void CompleteRender()
	{
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		CameraRendererManager instance = SingletonComponent<CameraRendererManager>.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			state = CameraRendererState.Invalid;
			return;
		}
		if (state != CameraRendererState.Rendering)
		{
			throw new InvalidOperationException($"CameraRenderer cannot complete render in state {state}");
		}
		if (_task == null)
		{
			Debug.LogError((object)"CameraRenderer: Trying to complete render but no task is allocated?", (Object)(object)entity);
			state = CameraRendererState.Invalid;
		}
		else
		{
			if (((CustomYieldInstruction)_task).keepWaiting)
			{
				return;
			}
			if (ObjectEx.IsUnityNull(rc) || !entity.IsValid())
			{
				instance.ReturnTask(ref _task);
				state = CameraRendererState.Invalid;
				return;
			}
			if ((Object)(object)rc.GetEyes() == (Object)null)
			{
				instance.ReturnTask(ref _task);
				state = CameraRendererState.Invalid;
				return;
			}
			List<Connection> list = Pool.Get<List<Connection>>();
			List<Connection> list2 = Pool.Get<List<Connection>>();
			List<Connection> list3 = Pool.Get<List<Connection>>();
			Server.GetCameraViewers(new CameraTarget(entity.net.ID), list, list2, list3);
			byte[] array = Shared.ArrayPool.Rent(_sampleCount * 4);
			List<EntityId> list4 = Pool.Get<List<EntityId>>();
			List<EntityId> list5 = Pool.Get<List<EntityId>>();
			int dataBufferLength = _task.ExtractRayData(array, list4, list5);
			List<ProbeResult> probed = Pool.Get<List<ProbeResult>>();
			ReadProbes(probed);
			instance.ReturnTask(ref _task);
			double realtimeSinceStartup = TimeEx.realtimeSinceStartup;
			_renderCount++;
			List<BasePlayer> list6 = Pool.Get<List<BasePlayer>>();
			FindSeenPlayers(list5, list6);
			Pool.FreeUnmanaged<EntityId>(ref list5);
			if (list3.Count > 0)
			{
				MarkEntitiesSeen(list4, list6, probed);
			}
			else if (_visibleEntities.Count > 0)
			{
				ForgetVisibleEntities();
			}
			Pool.FreeUnmanaged<ProbeResult>(ref probed);
			if (_colliderEntities.Count > 8192)
			{
				TrimColliderEntities();
			}
			UpdateCollidersMap(list4, list2.Count > 0);
			Pool.FreeUnmanaged<EntityId>(ref list4);
			if (list2.Count > 0)
			{
				BroadcastRays(list2, list6, array, dataBufferLength, _sampleCount);
			}
			else
			{
				_rayPlayers.Clear();
				Shared.ArrayPool.Return(array);
			}
			Pool.FreeUnmanaged<BasePlayer>(ref list6);
			if (list3.Count > 0)
			{
				BroadcastView(list3, realtimeSinceStartup);
			}
			else
			{
				_sentEntityViewers.Clear();
			}
			CameraTrees.SendToViewers(list, ((Component)entity).transform.position);
			_sampleOffset = _nextSampleOffset;
			bool flag = list.Count > 0;
			Pool.FreeUnmanaged<Connection>(ref list);
			Pool.FreeUnmanaged<Connection>(ref list2);
			Pool.FreeUnmanaged<Connection>(ref list3);
			if (!flag)
			{
				state = CameraRendererState.Invalid;
				return;
			}
			_lastRenderTimestamp = TimeEx.realtimeSinceStartup;
			state = CameraRendererState.WaitingToRender;
		}
	}

	private void BroadcastView(List<Connection> viewers, double now)
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		AppBroadcast val = Pool.Get<AppBroadcast>();
		try
		{
			val.cameraView = Pool.Get<AppCameraView>();
			val.cameraView.verticalFov = _fieldOfView;
			val.cameraView.hour = (((Object)(object)TOD_Sky.Instance != (Object)null) ? TOD_Sky.Instance.Cycle.Hour : 12f);
			Matrix4x4 eyesMatrix = rc.GetEyesMatrix();
			Vector3 position = eyesMatrix.GetPosition();
			Quaternion rotation = eyesMatrix.rotation;
			Extrapolate(CameraBody(), ref position, ref rotation);
			val.cameraView.cameraPosition = position;
			val.cameraView.cameraRotation = rotation.eulerAngles * (MathF.PI / 180f);
			val.cameraView.time = Time.unscaledTimeAsDouble;
			bool flag = false;
			foreach (Connection viewer in viewers)
			{
				flag |= !_sentEntityViewers.Contains(viewer);
			}
			_sentEntityViewers.Clear();
			_sentEntityViewers.UnionWith(viewers);
			WriteVisibleEntities(val.cameraView, _renderTransform.GetPosition(), now, flag);
			Server.Broadcast(viewers, val);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private void UpdateCollidersMap(List<EntityId> foundColliderIds, bool rayView)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bb: Unknown result type (might be due to invalid IL or missing references)
		List<EntityId> list = Pool.Get<List<EntityId>>();
		foreach (EntityId key in _knownColliders.Keys)
		{
			list.Add(key);
		}
		List<EntityId> list2 = Pool.Get<List<EntityId>>();
		foreach (EntityId item2 in list)
		{
			if (_knownColliders.TryGetValue(item2, out (byte, int) value))
			{
				if (value.Item2 > entityMaxAge)
				{
					list2.Add(item2);
				}
				else
				{
					_knownColliders[item2] = (value.Item1, value.Item2 + 1);
				}
			}
		}
		Pool.FreeUnmanaged<EntityId>(ref list);
		foreach (EntityId item3 in list2)
		{
			_knownColliders.Remove(item3);
		}
		Pool.FreeUnmanaged<EntityId>(ref list2);
		List<(EntityId, int)> evictable = Pool.Get<List<(EntityId, int)>>();
		int nextEvictable = -1;
		for (int i = 0; i < foundColliderIds.Count; i++)
		{
			EntityId val = foundColliderIds[i];
			if (_knownColliders.TryGetValue(val, out (byte, int) value2))
			{
				_knownColliders[val] = (value2.Item1, 0);
			}
			else
			{
				if (!rayView)
				{
					continue;
				}
				bool flag = _knownColliders.Count >= 512;
				if (!flag || i < 512)
				{
					Collider collider = CameraBurstUtil.GetCollider(val);
					if (!((Object)(object)collider == (Object)null) && (!flag || FreeColliderSlot(evictable, ref nextEvictable)))
					{
						byte item = (byte)((collider is TerrainCollider) ? 1 : GetMaterialIndex(collider.sharedMaterial));
						_knownColliders[val] = (item, 0);
					}
				}
			}
		}
		Pool.FreeUnmanaged<(EntityId, int)>(ref evictable);
	}

	private bool FreeColliderSlot(List<(EntityId Id, int Age)> evictable, ref int nextEvictable)
	{
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		if (nextEvictable < 0)
		{
			foreach (var (item, tuple2) in _knownColliders)
			{
				if (tuple2.Item2 > 0)
				{
					evictable.Add((item, tuple2.Item2));
				}
			}
			evictable.Sort(ByAgeDescending);
			nextEvictable = 0;
		}
		while (nextEvictable < evictable.Count)
		{
			EntityId item2 = evictable[nextEvictable++].Id;
			if (_knownColliders.TryGetValue(item2, out (byte, int) value) && value.Item2 > 0)
			{
				_knownColliders.Remove(item2);
				return true;
			}
		}
		return false;
	}

	private void FindSeenPlayers(List<EntityId> colliderIds, List<BasePlayer> players)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		int lookups = 0;
		foreach (EntityId colliderId in colliderIds)
		{
			if (TryEntityOf(colliderId, ref lookups, out var ent) && ent is BasePlayer basePlayer && basePlayer.IsValid() && !players.Contains(basePlayer))
			{
				players.Add(basePlayer);
			}
		}
	}

	private void MarkEntitiesSeen(List<EntityId> colliderIds, List<BasePlayer> seenPlayers, List<ProbeResult> probed)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		Vector3 position = ((Component)entity).transform.position;
		foreach (BasePlayer seenPlayer in seenPlayers)
		{
			TryMarkSeen(seenPlayer, position);
		}
		int lookups = 0;
		foreach (EntityId colliderId in colliderIds)
		{
			if (TryEntityOf(colliderId, ref lookups, out var ent))
			{
				TryMarkSeen(ent, position);
			}
		}
		foreach (ProbeResult item in probed)
		{
			if (!item.Hit || (TryEntityOf(item.ColliderId, ref lookups, out var ent2) && (Object)(object)ent2 == (Object)(object)item.Entity))
			{
				TryMarkSeen(item.Entity, position);
			}
		}
	}

	private bool TryEntityOf(EntityId colliderId, ref int lookups, out BaseEntity ent)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		if (_colliderEntities.TryGetValue(colliderId, out (BaseEntity, int) value))
		{
			(ent, _) = value;
		}
		else
		{
			if (maxEntityLookups > 0 && lookups >= maxEntityLookups)
			{
				ent = null;
				return false;
			}
			lookups++;
			ent = FindServerEntity(CameraBurstUtil.GetCollider(colliderId));
		}
		_colliderEntities[colliderId] = (ent, _renderCount);
		return true;
	}

	private void TryMarkSeen(BaseEntity ent, Vector3 cameraPosition)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)ent == (Object)null || (Object)(object)ent == (Object)(object)entity || !ent.IsValid() || CameraTrees.IsSent(ent, cameraPosition, treeRadius) || IsPlayerTooFar(ent, _renderTransform.GetPosition()))
		{
			return;
		}
		MarkSeen(ent);
		if (ent is BasePlayer basePlayer)
		{
			BaseMountable mounted = basePlayer.GetMounted();
			if (mounted != null && (Object)(object)mounted != (Object)(object)entity && mounted.IsValid())
			{
				MarkSeen(mounted);
			}
		}
		if (ent is BaseVehicleModule { Vehicle: { } vehicle } && (Object)(object)vehicle != (Object)(object)entity && vehicle.IsValid())
		{
			MarkSeen(vehicle);
		}
		if (!(ent is PlanterBox))
		{
			return;
		}
		foreach (BaseEntity child in ent.children)
		{
			if (child is GrowableEntity ent2 && ent2.IsValid())
			{
				MarkSeen(ent2);
			}
		}
	}

	private void ChooseProbes(in Matrix4x4 cameraTransform)
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		_probeEntities.Clear();
		_probeTargets.Clear();
		int num = Mathf.Clamp(maxProbes, 0, 128);
		if (num == 0 || _sentEntityViewers.Count == 0)
		{
			return;
		}
		Vector3 cameraPos = cameraTransform.GetPosition();
		Quaternion inverseRotation = Quaternion.Inverse(cameraTransform.rotation);
		float halfHeight = Mathf.Tan(MathF.PI / 360f * _fieldOfView);
		float halfWidth = halfHeight * (float)width / (float)height;
		int num2 = Mathf.Max(1, entityRetentionRenders / 2);
		List<(int, BaseEntity)> list = Pool.Get<List<(int, BaseEntity)>>();
		foreach (VisibleEntityState value in _visibleEntities.Values)
		{
			if (value.Entity.IsValid() && !(value.Entity is BasePlayer) && _renderCount - value.LastSeenRender >= num2)
			{
				list.Add((value.LastSeenRender, value.Entity));
			}
		}
		list.Sort(((int LastSeenRender, BaseEntity Entity) a, (int LastSeenRender, BaseEntity Entity) b) => a.LastSeenRender.CompareTo(b.LastSeenRender));
		for (int num3 = 0; num3 < list.Count; num3++)
		{
			if (_probeEntities.Count >= num)
			{
				break;
			}
			TryProbe(list[num3].Item2);
		}
		Pool.FreeUnmanaged<(int, BaseEntity)>(ref list);
		if (!(probeRadius > 0f) || _renderCount % 10 != 0)
		{
			return;
		}
		int inSphere = BaseEntity.Query.Server.GetInSphere(cameraPos, probeRadius, _probeSearchResults, HidesFromRaysFilter);
		for (int num4 = 0; num4 < inSphere; num4++)
		{
			if (_probeEntities.Count >= num)
			{
				break;
			}
			BaseEntity baseEntity = _probeSearchResults[num4];
			if ((Object)(object)baseEntity != (Object)(object)entity && baseEntity.IsValid() && !_visibleEntities.ContainsKey(baseEntity.net.ID))
			{
				TryProbe(baseEntity);
			}
		}
		Array.Clear(_probeSearchResults, 0, inSphere);
		void TryProbe(BaseEntity ent)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0032: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0064: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			//IL_0072: Unknown result type (might be due to invalid IL or missing references)
			//IL_007f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0099: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
			OBB val = ent.WorldSpaceBounds();
			Vector3 val2 = val.position + val.rotation * Vector3.Scale(ProbeOffsets[(_renderCount + _probeTargets.Count) % ProbeOffsets.Length], val.extents);
			Vector3 val3 = inverseRotation * (val2 - cameraPos);
			if (!(val3.z <= 0.01f) && !(val3.z > farPlane) && !(Mathf.Abs(val3.y) > halfHeight * val3.z) && !(Mathf.Abs(val3.x) > halfWidth * val3.z))
			{
				_probeEntities.Add(ent);
				_probeTargets.Add(val2);
			}
		}
	}

	private void ReadProbes(List<ProbeResult> probed)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < _probeEntities.Count; i++)
		{
			bool probeHit = _task.GetProbeHit(i, out var colliderId);
			probed.Add(new ProbeResult
			{
				Entity = _probeEntities[i],
				Hit = probeHit,
				ColliderId = colliderId
			});
		}
		_probeEntities.Clear();
		_probeTargets.Clear();
	}

	private static bool HidesFromRays(BaseEntity ent)
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		if (!_hidesFromRays.TryGetValue(ent.prefabID, out var value))
		{
			float num = 0f;
			float num2 = 0f;
			Collider[] componentsInChildren = ((Component)ent).GetComponentsInChildren<Collider>(true);
			foreach (Collider val in componentsInChildren)
			{
				if (!val.isTrigger && !((Object)(object)GameObjectEx.ToBaseEntity(((Component)val).gameObject) != (Object)(object)ent))
				{
					Bounds bounds = val.bounds;
					Vector3 size = bounds.size;
					float magnitude = size.magnitude;
					if (((1 << ((Component)val).gameObject.layer) & layerMask) != 0)
					{
						num = Mathf.Max(num, magnitude);
					}
					else
					{
						num2 = Mathf.Max(num2, magnitude);
					}
				}
			}
			value = (_hidesFromRays[ent.prefabID] = num2 > 2f * num);
		}
		return value;
	}

	private static bool IsPlayerTooFar(BaseEntity ent, Vector3 cameraPos)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		if (ent is BasePlayer)
		{
			return Vector3.Distance(((Component)ent).transform.position, cameraPos) > (float)playerMaxDistance;
		}
		return false;
	}

	private void MarkSeen(BaseEntity ent)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		NetworkableId iD = ent.net.ID;
		_visibleEntities.TryGetValue(iD, out var value);
		value.Entity = ent;
		value.LastSeenRender = _renderCount;
		_visibleEntities[iD] = value;
	}

	private static uint StageModel(GrowableEntity crop)
	{
		GameObjectRef skinObject = crop.Properties.stages[(int)crop.State].skinObject;
		if (skinObject == null || !skinObject.isValid)
		{
			return 0u;
		}
		return skinObject.resourceID;
	}

	private static float CropValue(float value)
	{
		return Mathf.Round(value / 0.05f) * 0.05f;
	}

	private static float Growth(GrowableEntity crop)
	{
		return CropValue(Mathf.Clamp01(crop.StageProgressFraction));
	}

	private static float FruitScale(GrowableEntity crop)
	{
		if (crop.State != PlantProperties.State.Fruiting)
		{
			return 1f;
		}
		return CropValue(crop.Properties.fruitVisualScaleCurve.Evaluate(crop.StageProgressFraction));
	}

	private static float CropHealth(GrowableEntity crop)
	{
		return CropValue(Mathf.Clamp01(crop.health / 10f));
	}

	private void TrimColliderEntities()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		List<(EntityId, int)> list = Pool.Get<List<(EntityId, int)>>();
		foreach (var (item, tuple2) in _colliderEntities)
		{
			list.Add((item, tuple2.Item2));
		}
		list.Sort(ByLastHitRender);
		for (int i = 0; i < list.Count / 2 && list[i].Item2 < _renderCount; i++)
		{
			_colliderEntities.Remove(list[i].Item1);
		}
		Pool.FreeUnmanaged<(EntityId, int)>(ref list);
	}

	private void ForgetVisibleEntities()
	{
		foreach (VisibleEntityState value in _visibleEntities.Values)
		{
			VisibleEntity sent = value.Sent;
			if (sent != null)
			{
				sent.Dispose();
			}
		}
		_visibleEntities.Clear();
		_sentEntityViewers.Clear();
		_lastAllEntitiesTimestamp = 0.0;
	}

	private static BaseEntity FindServerEntity(Collider collider)
	{
		if ((Object)(object)collider == (Object)null || collider is TerrainCollider)
		{
			return null;
		}
		return ServerEntityOf(GameObjectEx.ToBaseEntity(collider));
	}

	private static BaseEntity ServerEntityOf(BaseEntity ent)
	{
		return ent;
	}

	private void WriteVisibleEntities(AppCameraView cameraView, Vector3 cameraPos, double now, bool all)
	{
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		all |= now - _lastAllEntitiesTimestamp >= (double)allEntitiesInterval;
		if (all)
		{
			_lastAllEntitiesTimestamp = now;
		}
		cameraView.allEntities = all;
		cameraView.visibleEntities = Pool.Get<List<VisibleEntity>>();
		cameraView.removedEntities = Pool.Get<List<NetworkableId>>();
		List<NetworkableId> list = Pool.Get<List<NetworkableId>>();
		list.AddRange(_visibleEntities.Keys);
		foreach (NetworkableId item in list)
		{
			VisibleEntityState visible = _visibleEntities[item];
			BaseEntity baseEntity = visible.Entity;
			if (!baseEntity.IsValid() || _renderCount - visible.LastSeenRender > entityRetentionRenders || IsPlayerTooFar(baseEntity, cameraPos))
			{
				VisibleEntity sent = visible.Sent;
				if (sent != null)
				{
					sent.Dispose();
				}
				_visibleEntities.Remove(item);
				cameraView.removedEntities.Add(ObscureEntityId(item));
				continue;
			}
			if (visible.Sent != null && LooksUnchanged(baseEntity, in visible))
			{
				if (all)
				{
					cameraView.visibleEntities.Add(visible.Sent.Copy());
				}
				continue;
			}
			VisibleEntity val = DescribeEntity(baseEntity, cameraPos);
			if (!all && visible.Sent != null && IsSame(visible.Sent, val))
			{
				val.Dispose();
				continue;
			}
			VisibleEntity sent2 = visible.Sent;
			if (sent2 != null)
			{
				sent2.Dispose();
			}
			visible.Sent = val;
			visible.SentRotation = ((Component)baseEntity).transform.rotation;
			_visibleEntities[item] = visible;
			cameraView.visibleEntities.Add(val.Copy());
		}
		Pool.FreeUnmanaged<NetworkableId>(ref list);
	}

	private static void Extrapolate(Rigidbody body, ref Vector3 position, ref Quaternion rotation)
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)body == (Object)null) && !body.isKinematic)
		{
			float num = Time.time - Time.fixedTime;
			Vector3 val = body.angularVelocity * (num * 57.29578f);
			position += body.GetPointVelocity(position) * num;
			rotation = Quaternion.AngleAxis(val.magnitude, val.normalized) * rotation;
		}
	}

	private static double PoseTime(Rigidbody body)
	{
		double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
		if ((Object)(object)body == (Object)null || body.isKinematic || Time.timeScale <= 0f)
		{
			return unscaledTimeAsDouble;
		}
		return unscaledTimeAsDouble - (Time.timeAsDouble - Time.fixedTimeAsDouble) / (double)Time.timeScale;
	}

	private Rigidbody CameraBody()
	{
		Transform parent = ((Component)entity).transform.parent;
		if (!_bodyFound || (Object)(object)parent != (Object)(object)_bodyParent)
		{
			_body = ((Component)entity).GetComponentInParent<Rigidbody>();
			_bodyParent = parent;
			_bodyFound = true;
		}
		return _body;
	}

	private VisibleEntity DescribeEntity(BaseEntity ent, Vector3 cameraPos)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_021d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0266: Unknown result type (might be due to invalid IL or missing references)
		//IL_026b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024c: Unknown result type (might be due to invalid IL or missing references)
		//IL_025b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0260: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c4: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = ((Component)ent).transform;
		VisibleEntity val = Pool.Get<VisibleEntity>();
		val.entityId = ObscureEntityId(ent.net.ID);
		val.prefabId = ent.prefabID;
		Vector3 position = transform.position;
		Quaternion rotation = transform.rotation;
		Rigidbody body = default;
		if (((Component)ent).TryGetComponent<Rigidbody>(ref body))
		{
			Extrapolate(body, ref position, ref rotation);
		}
		val.position = position;
		val.rotation = rotation.eulerAngles;
		val.scale = transform.lossyScale.x;
		val.flags = (int)ent.flags;
		if (ent is SpinnerWheel spinnerWheel && (Object)(object)spinnerWheel.wheel != (Object)null)
		{
			val.spin = spinnerWheel.wheel.localEulerAngles;
		}
		List<Quaternion> list = CurrentPivots(ent);
		if (list.Count > 0)
		{
			val.pivots = Pool.Get<List<Vector4>>();
			foreach (Quaternion item in list)
			{
				val.pivots.Add(new Vector4(item.x, item.y, item.z, item.w));
			}
		}
		List<float> list2 = CurrentValues(ent);
		if (list2.Count > 0)
		{
			val.values = Pool.Get<List<float>>();
			val.values.AddRange(list2);
		}
		(val.lastEvent, val.eventCount) = CameraMotion.LatestEvent(ent);
		if (ent is ElectricWindmill electricWindmill)
		{
			val.windSpeed = electricWindmill.WindSpeedScale;
			val.windAim = WindAim(electricWindmill);
		}
		val.fruitScale = 1f;
		val.health = 1f;
		if (ent is GrowableEntity crop)
		{
			val.model = StageModel(crop);
			val.growth = Growth(crop);
			val.fruitScale = FruitScale(crop);
			val.health = CropHealth(crop);
		}
		if (ent is BasePlayer basePlayer)
		{
			BaseMountable mounted = basePlayer.GetMounted();
			Quaternion val4;
			if ((Object)(object)mounted != (Object)null)
			{
				val4 = MountedRotation(mounted);
				val.rotation = val4.eulerAngles;
			}
			else if (basePlayer.eyes != null)
			{
				val4 = basePlayer.eyes.rotation;
				val.rotation = new Vector3(0f, val4.eulerAngles.y, 0f);
			}
			if (Vector3.Distance(transform.position, cameraPos) <= (float)playerNameMaxDistance)
			{
				val.name = basePlayer.displayName;
			}
			val.player = DescribePlayer(basePlayer);
			if ((Object)(object)mounted != (Object)null && mounted.net != null)
			{
				val.player.mountId = ObscureEntityId(mounted.net.ID);
			}
		}
		else if (ent is BuildingBlock buildingBlock)
		{
			val.grade = (int)buildingBlock.grade;
			val.skin = buildingBlock.skinID;
			val.modelState = buildingBlock.modelState;
			val.color = buildingBlock.colorId;
			val.wallpaperSkin = buildingBlock.wallpaperID;
			val.wallpaperSkin2 = buildingBlock.wallpaperID2;
			val.wallpaperRotation = buildingBlock.wallpaperRotation;
			val.wallpaperRotation2 = buildingBlock.wallpaperRotation2;
		}
		else if (ent is Mannequin mannequin)
		{
			val.figure = DescribeFigure(mannequin);
			val.figurePose = mannequin.PoseIndex;
		}
		if (ent is IceFence iceFence)
		{
			val.variant = iceFence.GetStyleFromID();
		}
		else if (ent is RidableHorse ridableHorse)
		{
			val.variant = Array.IndexOf(ridableHorse.breeds, ridableHorse.GetBreed()) + 1;
		}
		else if (ent is ConstructableEntity { states: not null } constructableEntity)
		{
			val.variant = BuildStage(constructableEntity);
		}
		else if (ent is BaseVehicleModule module)
		{
			val.variant = ShownParts(module);
		}
		else if (ent is ModularCarGarage modularCarGarage)
		{
			val.variant = (modularCarGarage.LiftShownUp ? 1 : 0);
		}
		else if (ent is LivestockAnimal livestockAnimal)
		{
			bool flag = (Object)(object)livestockAnimal.PatternSet != (Object)null && livestockAnimal.PatternSet.Range is LivestockPatternRange;
			val.variant = (livestockAnimal.IsMale ? 1 : 0) | (CoatShade(livestockAnimal.Genes, LivestockGene.Dung) << 1) | (flag ? (CoatShade(livestockAnimal.Genes, LivestockGene.Yield) << 3) : 0);
			val.coatSeed = (int)ObscureEntityId((uint)livestockAnimal.CoatSeed, _entityIdKey0, _entityIdKey1);
		}
		return val;
	}

	private static Quaternion MountedRotation(BaseMountable mount)
	{
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		Transform mountAnchor = mount.mountAnchor;
		if (!(mount is Mortar mortar))
		{
			if (!(mount is ComputerStation) && !(mount is SatelliteControlComputer) && !(mount is WaterWheelMountable))
			{
				if ((mount is SlotMachine || mount is PTBoatTurret) && (Object)(object)mountAnchor != (Object)null)
				{
					return mountAnchor.rotation;
				}
			}
			else if ((Object)(object)mountAnchor != (Object)null)
			{
				return Quaternion.LookRotation(mountAnchor.forward, ((Component)mount).transform.up);
			}
		}
		else if ((Object)(object)mortar.yawTransform != (Object)null)
		{
			return Quaternion.LookRotation(mortar.yawTransform.forward, mortar.yawTransform.up);
		}
		return Quaternion.LookRotation(((Component)mount).transform.forward, ((Component)mount).transform.up);
	}

	private static VisiblePlayer DescribeFigure(Mannequin mannequin)
	{
		VisiblePlayer val = Pool.Get<VisiblePlayer>();
		val.wearing = Pool.Get<List<int>>();
		val.wearingParts = Pool.Get<List<uint>>();
		List<Item> list = mannequin.inventory?.itemList;
		if (list != null)
		{
			foreach (Item item in list)
			{
				val.wearing.Add(item.info.itemid);
				val.wearingParts.Add(RandomParts(item, female: false));
			}
		}
		if (_mannequinBodyParts == null)
		{
			_mannequinBodyParts = new List<uint>();
			SkinSetCollection skinSetCollection = FileSystem.Load<SkinSetCollection>("assets/content/player/clothing/skin/player.skinset.mannequin.asset", true);
			SkinSet skinSet = (((Object)(object)skinSetCollection != (Object)null) ? skinSetCollection.Get(0f, 0f) : null);
			_mannequinSkinSet = (((Object)(object)skinSet != (Object)null) ? AddSkinSetParts(skinSet, 0f, _mannequinBodyParts) : 0u);
		}
		val.bodyParts = Pool.Get<List<uint>>();
		val.bodyParts.AddRange(_mannequinBodyParts);
		val.skinSet = _mannequinSkinSet;
		val.carried = Pool.Get<List<HeldItem>>();
		return val;
	}

	private static bool WearsAsSent(Mannequin mannequin, VisiblePlayer sent)
	{
		List<Item> list = mannequin.inventory?.itemList;
		int num = list?.Count ?? 0;
		if (sent?.wearing == null || sent.wearing.Count != num)
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			if (list[i].info.itemid != sent.wearing[i] || RandomParts(list[i], female: false) != sent.wearingParts[i])
			{
				return false;
			}
		}
		return true;
	}

	private static VisiblePlayer DescribePlayer(BasePlayer player)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		VisiblePlayer val = Pool.Get<VisiblePlayer>();
		val.pose = (PlayerPose)(player.IsSleeping() ? 2 : (player.IsIncapacitated() ? 3 : (player.isMounted ? 4 : (player.IsSwimming() ? 5 : (player.IsDucked() ? 1 : 0)))));
		ModelState modelState = player.modelState;
		if (modelState != null)
		{
			val.modelFlags = modelState.flags & -26627;
			val.mountPose = (modelState.mounted ? modelState.poseType : 0);
			val.waterLevel = Mathf.Round(modelState.waterLevel * 10f) / 10f;
		}
		BaseMountable mounted = player.GetMounted();
		if ((Object)(object)mounted != (Object)null && (modelState == null || !modelState.mounted))
		{
			val.modelFlags = (val.modelFlags | 0x204) & -65;
			val.mountPose = (int)mounted.mountPose;
		}
		if (player.eyes != null)
		{
			Quaternion rotation = player.eyes.rotation;
			float num = Mathf.DeltaAngle(0f, rotation.eulerAngles.x);
			val.lookPitch = Mathf.Round(num / 2f) * 2f;
		}
		val.gesture = player.CurrentGestureId;
		val.bodyParts = Pool.Get<List<uint>>();
		val.skinSet = AddBodyParts(player, val.bodyParts, out var female);
		val.wearing = Pool.Get<List<int>>();
		val.wearingParts = Pool.Get<List<uint>>();
		List<Item> list = player.inventory?.containerWear?.itemList;
		if (list != null)
		{
			foreach (Item item in list)
			{
				val.wearing.Add(item.info.itemid);
				val.wearingParts.Add(RandomParts(item, female));
			}
		}
		HeldEntity heldEntity = player.GetHeldEntity();
		BaseMountable mounted2 = player.GetMounted();
		val.mountPrefabId = (((Object)(object)mounted2 != (Object)null) ? mounted2.prefabID : 0u);
		AddWornWhile(val, ((Object)(object)mounted2 != (Object)null) ? mounted2.wearWhileMounted : null);
		AddWornWhile(val, ((Object)(object)heldEntity != (Object)null) ? heldEntity.WearableWhileEquipped : null);
		val.held = (((Object)(object)heldEntity != (Object)null) ? DescribeHeld(heldEntity) : null);
		val.carried = Pool.Get<List<HeldItem>>();
		foreach (BaseEntity child in player.children)
		{
			if (child is HeldEntity heldEntity2 && (Object)(object)heldEntity2 != (Object)(object)heldEntity && !heldEntity2.IsDisabled() && (heldEntity2.IsDeployed() || heldEntity2.IsShield))
			{
				HeldItem val2 = DescribeHeld(heldEntity2);
				val2.holstered = !heldEntity2.IsDeployed();
				val.carried.Add(val2);
			}
		}
		val.heldAction = (int)player.LastHeldAnimationSignal;
		val.heldActionCount = player.HeldAnimationSignalCount;
		return val;
	}

	private static void AddWornWhile(VisiblePlayer described, ItemModWearable wearable)
	{
		ItemDefinition itemDefinition = (((Object)(object)wearable != (Object)null) ? ((Component)wearable).GetComponent<ItemDefinition>() : null);
		if ((Object)(object)itemDefinition != (Object)null)
		{
			described.wearing.Add(itemDefinition.itemid);
			described.wearingParts.Add(0u);
		}
	}

	private static HeldItem DescribeHeld(HeldEntity held)
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		HeldItem val = Pool.Get<HeldItem>();
		val.prefabId = held.prefabID;
		val.flags = (int)held.flags;
		val.attachments = Pool.Get<List<HeldAttachment>>();
		Vector3 val2 = default;
		Quaternion val3 = default;
		((Component)held).transform.GetPositionAndRotation(ref val2, ref val3);
		Quaternion val4 = Quaternion.Inverse(val3);
		Vector3 val5 = default;
		Quaternion val6 = default;
		foreach (BaseEntity child in held.children)
		{
			if (child is ProjectileWeaponMod)
			{
				((Component)child).transform.GetPositionAndRotation(ref val5, ref val6);
				HeldAttachment val7 = Pool.Get<HeldAttachment>();
				val7.prefabId = child.prefabID;
				val7.position = val4 * (val5 - val2);
				Quaternion val8 = val4 * val6;
				val7.rotation = val8.eulerAngles;
				val7.flags = (int)child.flags;
				val.attachments.Add(val7);
			}
		}
		return val;
	}

	private static uint AddBodyParts(BasePlayer player, List<uint> parts, out bool female)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		if (!_bodyParts.TryGetValue(player.userID, out (uint[], uint, bool) value))
		{
			State val = Random.state;
			List<uint> list = new List<uint>();
			uint item = PickBodyParts(player, list, out var female2);
			Random.state = val;
			if (_bodyParts.Count >= 1024)
			{
				_bodyParts.Clear();
			}
			value = (_bodyParts[player.userID] = (list.ToArray(), item, female2));
		}
		parts.AddRange(value.Item1);
		female = value.Item3;
		return value.Item2;
	}

	private static uint PickBodyParts(BasePlayer player, List<uint> parts, out bool female)
	{
		BasePlayer.GetPlayerRandomBodyDetails(player.userID, out var skinType, out var _, out var _, out var meshNumber, out var hairNumber, out var _, out var meshSubNumber, out var _);
		female = skinType == 1;
		SkinSetCollection skinSetCollection = ((skinType == 1) ? (_femaleSkinSets ?? (_femaleSkinSets = FileSystem.Load<SkinSetCollection>("assets/content/player/clothing/skin/player.skinset.female.asset", true))) : (_maleSkinSets ?? (_maleSkinSets = FileSystem.Load<SkinSetCollection>("assets/content/player/clothing/skin/player.skinset.male.asset", true))));
		SkinSet skinSet = (((Object)(object)skinSetCollection != (Object)null) ? skinSetCollection.Get(meshNumber, meshSubNumber) : null);
		if (!((Object)(object)skinSet != (Object)null))
		{
			return 0u;
		}
		return AddSkinSetParts(skinSet, hairNumber, parts);
	}

	private static uint RandomParts(Item item, bool female)
	{
		if (!_randomParts.TryGetValue((item.info.itemid, female), out var value))
		{
			ItemModWearable component = ((Component)item.info).GetComponent<ItemModWearable>();
			GameObjectRef gameObjectRef;
			if ((Object)(object)component == (Object)null)
			{
				gameObjectRef = null;
			}
			else
			{
				gameObjectRef = ((female && component.entityPrefabFemale.isValid) ? component.entityPrefabFemale : component.entityPrefab);
			}
			object obj;
			if (gameObjectRef == null || !gameObjectRef.isValid)
			{
				obj = null;
			}
			else
			{
				GameObject val = gameObjectRef.Get();
				obj = ((val == null) ? null : val.GetComponent<Wearable>()?.randomParts);
			}
			value = (Wearable.PartRandomizer[])obj;
			value = (_randomParts[(item.info.itemid, female)] = ((value != null && value.Length != 0) ? value : null));
		}
		if (value == null)
		{
			return 0u;
		}
		uint num = (uint)item.uid.Value;
		uint num2 = 2147483648u;
		for (int i = 0; i < value.Length && i < 7; i++)
		{
			Wearable.PartCollection[] groups = value[i].groups;
			if (groups != null && groups.Length != 0)
			{
				num2 |= (uint)((SeedRandom.Range(ref num, 0, groups.Length) & 0xF) << i * 4);
			}
		}
		return num2;
	}

	private static uint AddSkinSetParts(SkinSet skinSet, float hairNumber, List<uint> parts)
	{
		Add(skinSet.Head);
		Add(skinSet.CensoredTorso);
		Add(skinSet.CensoredLegs);
		Add(skinSet.Feet);
		Add(skinSet.Hands);
		if ((Object)(object)skinSet.HairCollection != (Object)null)
		{
			HairType[] array = new HairType[3]
			{
				HairType.Head,
				HairType.Eyebrow,
				HairType.Facial
			};
			foreach (HairType hairType in array)
			{
				HairSetCollection.HairSetEntry[] listByType = skinSet.HairCollection.GetListByType(hairType);
				if (listByType != null && listByType.Length != 0)
				{
					Add(skinSet.HairCollection.Get(hairType, PlayerModelHair.GetRandomHairType(hairNumber, (int)hairType)).HairPrefab);
				}
			}
		}
		return StringEx.ManifestHash(((Object)skinSet).name);
		void Add(GameObjectRef part)
		{
			if (part != null && part.isValid)
			{
				parts.Add(StringEx.ManifestHash(part.resourcePath));
			}
		}
	}

	private static bool LooksUnchanged(BaseEntity ent, in VisibleEntityState visible)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		if (ent is BasePlayer)
		{
			return false;
		}
		VisibleEntity sent = visible.Sent;
		Vector3 val = default;
		Quaternion val2 = default;
		((Component)ent).transform.GetPositionAndRotation(ref val, ref val2);
		Vector3 val3 = val - sent.position;
		if (val3.sqrMagnitude >= 0.0001f || Quaternion.Angle(val2, visible.SentRotation) >= 0.5f || ent.flags != (BaseEntity.Flags)sent.flags || (ent is GrowableEntity crop && (StageModel(crop) != sent.model || Growth(crop) != sent.growth || FruitScale(crop) != sent.fruitScale || CropHealth(crop) != sent.health)) || (ent is SpinnerWheel spinnerWheel && (Object)(object)spinnerWheel.wheel != (Object)null && Quaternion.Angle(spinnerWheel.wheel.localRotation, Quaternion.Euler(sent.spin)) >= 0.5f) || !SamePivots(CurrentPivots(ent), sent.pivots) || !SameValues(CurrentValues(ent), sent.values) || CameraMotion.LatestEvent(ent).Count != sent.eventCount || (ent is ElectricWindmill electricWindmill && (!Mathf.Approximately(electricWindmill.WindSpeedScale, sent.windSpeed) || Mathf.Abs(Mathf.DeltaAngle(WindAim(electricWindmill), sent.windAim)) >= 0.5f)) || (ent is Mannequin mannequin && (mannequin.PoseIndex != sent.figurePose || !WearsAsSent(mannequin, sent.figure))) || (ent is ConstructableEntity { states: not null } constructableEntity && BuildStage(constructableEntity) != sent.variant) || (ent is BaseVehicleModule module && ShownParts(module) != sent.variant) || (ent is ModularCarGarage modularCarGarage && (modularCarGarage.LiftShownUp ? 1 : 0) != sent.variant))
		{
			return false;
		}
		if (ent is BuildingBlock buildingBlock)
		{
			if (buildingBlock.grade == (BuildingGrade.Enum)sent.grade && buildingBlock.skinID == sent.skin && buildingBlock.modelState == sent.modelState && buildingBlock.colorId == sent.color && buildingBlock.wallpaperID == sent.wallpaperSkin && buildingBlock.wallpaperID2 == sent.wallpaperSkin2 && buildingBlock.wallpaperRotation == sent.wallpaperRotation)
			{
				return buildingBlock.wallpaperRotation2 == sent.wallpaperRotation2;
			}
			return false;
		}
		return true;
	}

	private static int BuildStage(ConstructableEntity constructable)
	{
		return Array.FindLastIndex(constructable.states, (GameObject state) => (Object)(object)state != (Object)null && state.activeSelf) + 1;
	}

	private static int ShownParts(BaseVehicleModule module)
	{
		bool flag = module.Vehicle is ModularCar modularCar && modularCar.CarLock.HasALock && (modularCar.CarLock.CentralLockingIsOn || modularCar.CarLock.CodeEntryBlocked(null));
		return module.ShownConditionals() | 0x40000000 | (flag ? int.MinValue : 0);
	}

	private static List<Quaternion> CurrentPivots(BaseEntity ent)
	{
		PivotTransforms.Clear();
		PivotRotations.Clear();
		CameraMotion.GetPivots(ent, PivotTransforms);
		if (PivotTransforms.Count > 0)
		{
			CameraMotion.GetPivotRotations(ent, PivotTransforms, PivotRotations);
		}
		return PivotRotations;
	}

	private static bool SamePivots(List<Quaternion> current, List<Vector4> sent)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		if (current.Count != (sent?.Count ?? 0))
		{
			return false;
		}
		for (int i = 0; i < current.Count; i++)
		{
			if (Quaternion.Angle(current[i], ToQuaternion(sent[i])) >= 0.5f)
			{
				return false;
			}
		}
		return true;
	}

	private static bool SamePivots(List<Vector4> a, List<Vector4> b)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		int num = a?.Count ?? 0;
		if (num != (b?.Count ?? 0))
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			if (Quaternion.Angle(ToQuaternion(a[i]), ToQuaternion(b[i])) >= 0.5f)
			{
				return false;
			}
		}
		return true;
	}

	private static Quaternion ToQuaternion(Vector4 v)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		return new Quaternion(v.x, v.y, v.z, v.w);
	}

	private static List<float> CurrentValues(BaseEntity ent)
	{
		Values.Clear();
		CameraMotion.GetValues(ent, Values);
		return Values;
	}

	private static bool SameValues(List<float> a, List<float> b)
	{
		int num = a?.Count ?? 0;
		if (num != (b?.Count ?? 0))
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			if (Mathf.Abs(a[i] - b[i]) >= 0.001f)
			{
				return false;
			}
		}
		return true;
	}

	private static float WindAim(ElectricWindmill windmill)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		Vector3 windAimDir = windmill.GetWindAimDir(windmill.WindAimTime);
		return Mathf.Atan2(windAimDir.x, windAimDir.z) * 57.29578f;
	}

	private static bool IsSame(VisibleEntity a, VisibleEntity b)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = a.position - b.position;
		if (val.sqrMagnitude < 0.0001f && Quaternion.Angle(Quaternion.Euler(a.rotation), Quaternion.Euler(b.rotation)) < 0.5f && Quaternion.Angle(Quaternion.Euler(a.spin), Quaternion.Euler(b.spin)) < 0.5f && Vector3.Angle(a.aim, b.aim) < 0.5f && SamePivots(a.pivots, b.pivots) && SameValues(a.values, b.values) && a.lastEvent == b.lastEvent && a.eventCount == b.eventCount && Mathf.Approximately(a.windSpeed, b.windSpeed) && Mathf.Abs(Mathf.DeltaAngle(a.windAim, b.windAim)) < 0.5f && Mathf.Approximately(a.scale, b.scale) && a.flags == b.flags && a.grade == b.grade && a.skin == b.skin && a.modelState == b.modelState && a.color == b.color && a.wallpaperSkin == b.wallpaperSkin && a.wallpaperSkin2 == b.wallpaperSkin2 && a.wallpaperRotation == b.wallpaperRotation && a.wallpaperRotation2 == b.wallpaperRotation2 && a.model == b.model && a.growth == b.growth && a.fruitScale == b.fruitScale && a.health == b.health && a.variant == b.variant && a.coatSeed == b.coatSeed && a.figurePose == b.figurePose && a.name == b.name && IsSame(a.player, b.player))
		{
			return IsSame(a.figure, b.figure);
		}
		return false;
	}

	private static bool IsSame(VisiblePlayer a, VisiblePlayer b)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		if (a == null || b == null)
		{
			return a == b;
		}
		if (a.pose != b.pose || a.modelFlags != b.modelFlags || a.mountPose != b.mountPose || a.waterLevel != b.waterLevel || a.lookPitch != b.lookPitch || a.gesture != b.gesture || a.wearing.Count != b.wearing.Count || a.bodyParts.Count != b.bodyParts.Count || a.skinSet != b.skinSet || a.mountPrefabId != b.mountPrefabId || a.mountId != b.mountId)
		{
			return false;
		}
		for (int i = 0; i < a.wearing.Count; i++)
		{
			if (a.wearing[i] != b.wearing[i] || a.wearingParts[i] != b.wearingParts[i])
			{
				return false;
			}
		}
		for (int j = 0; j < a.bodyParts.Count; j++)
		{
			if (a.bodyParts[j] != b.bodyParts[j])
			{
				return false;
			}
		}
		if (a.heldAction != b.heldAction || a.heldActionCount != b.heldActionCount || !IsSame(a.held, b.held) || a.carried.Count != b.carried.Count)
		{
			return false;
		}
		for (int k = 0; k < a.carried.Count; k++)
		{
			if (!IsSame(a.carried[k], b.carried[k]))
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsSame(HeldItem a, HeldItem b)
	{
		if (a == null || b == null)
		{
			return a == b;
		}
		if (a.prefabId != b.prefabId || a.flags != b.flags || a.holstered != b.holstered || a.attachments.Count != b.attachments.Count)
		{
			return false;
		}
		for (int i = 0; i < a.attachments.Count; i++)
		{
			if (a.attachments[i].prefabId != b.attachments[i].prefabId || a.attachments[i].flags != b.attachments[i].flags)
			{
				return false;
			}
		}
		return true;
	}

	private static int CoatShade(int genome, LivestockGene gene)
	{
		float num = LivestockGeneRange.TraitFor(genome, gene);
		if (!(num < 0.25f))
		{
			if (!(num < 0.75f))
			{
				return 3;
			}
			return 2;
		}
		return 1;
	}

	private NetworkableId ObscureEntityId(NetworkableId realId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		return new NetworkableId(ObscureEntityId(realId.Value, _entityIdKey0, _entityIdKey1));
	}

	public static ulong ObscureEntityId(ulong realId, ulong key0, ulong key1)
	{
		ulong num = SipHash.Hash64(realId, key0, key1);
		if (num == 0L)
		{
			return 1uL;
		}
		return num;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static byte GetMaterialIndex(PhysicsMaterial material)
	{
		return AssetNameCache.GetName(material) switch
		{
			"Water" => (byte)2, 
			"Rock" => (byte)3, 
			"Stones" => (byte)4, 
			"Wood" => (byte)5, 
			"Metal" => (byte)6, 
			_ => (byte)0, 
		};
	}

	static CameraRenderer()
	{
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
	}
}
