using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using ConVar;
using Facepunch;
using Facepunch.MarchingCubes;
using Facepunch.Rust;
using Network;
using ProtoBuf;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Assertions;

public class SculptableRockCarving : BaseEntity, IUGCBrowserEntity, IServerFileReceiver, IMarchingCubesTarget, ISculptable, IDisposable
{
	private const int MaxUploadBytes = 655360;

	[Header("Sculptable Rock Carving")]
	[SerializeField]
	private SculptSdfAsset sdfAsset;

	public SDFSet SDFSet;

	[SerializeField]
	private GameObject sculptPreviewBlock;

	[SerializeField]
	private bool useSculptPreviewBlockRotation;

	[SerializeField]
	private GameObjectRef sculptDialogueRef;

	[Tooltip("For a material that shades by the surface's curvature: the marched meshes carry it in UV3")]
	[SerializeField]
	private bool writeCurvature;

	private static readonly GameObjectRef NoBasePlate = new GameObjectRef();

	private Mesh generationMesh;

	private Mesh[] generationLodMeshes;

	private uint __sync_crc;

	private bool __sync_everCarved;

	public override bool ShouldTransferAssociatedFiles => true;

	public uint[] GetContentCRCs
	{
		get
		{
			if (crc == 0)
			{
				return Array.Empty<uint>();
			}
			return new uint[1] { crc };
		}
	}

	public UGCType ContentType => UGCType.Sculpt;

	public List<ulong> EditingHistory => new List<ulong> { OwnerID };

	public BaseNetworkable UgcEntity => this;

	public string ContentString => string.Empty;

	[Sync(Autosave = true, RequireChange = false, InvalidateCache = true, Pack = false)]
	private uint crc
	{
		[CompilerGenerated]
		get
		{
			return __sync_crc;
		}
		[CompilerGenerated]
		set
		{
			__sync_crc = value;
			byte nameID = __GetWeaverID("crc");
			SV_SyncVarSend(nameID);
		}
	}

	[Sync(Autosave = true)]
	private bool everCarved
	{
		[CompilerGenerated]
		get
		{
			return __sync_everCarved;
		}
		[CompilerGenerated]
		set
		{
			if (!IsSyncVarEqual(__sync_everCarved, value))
			{
				__sync_everCarved = value;
				byte nameID = __GetWeaverID("everCarved");
				QueueSyncVar(nameID);
			}
		}
	}

	public Vector3Int GridResolution
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return sdfAsset.Resolution;
		}
	}

	public float3 GridOffset
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			return float3.op_Implicit(sdfAsset.GridOffset);
		}
	}

	public float GridScale => sdfAsset.GridScale;

	public Bounds GridBounds
	{
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			return new Bounds(-float3.op_Implicit(GridOffset) * GridScale, Vector3Int.op_Implicit(GridResolution) * GridScale);
		}
	}

	public SculptSdfAsset SdfAsset => sdfAsset;

	public bool HasSculptData
	{
		get
		{
			if ((Object)(object)sdfAsset != (Object)null)
			{
				return sdfAsset.IsBaked;
			}
			return false;
		}
	}

	Mesh IMarchingCubesTarget.TargetMesh => generationMesh;

	Mesh IMarchingCubesTarget.TargetMeshForCollision => null;

	MeshCollider IMarchingCubesTarget.TargetMeshCollider => null;

	bool IMarchingCubesTarget.WantsConvexCollider => false;

	bool IMarchingCubesTarget.WantsCurvature => writeCurvature;

	SDFSet IMarchingCubesTarget.SDFSet => SDFSet;

	Vector3 IMarchingCubesTarget.VertexOffset
	{
		get
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return float3.op_Implicit(GridOffset);
		}
	}

	float IMarchingCubesTarget.VertexScale => GridScale;

	int IMarchingCubesTarget.LodMeshCount => generationLodMeshes?.Length ?? 0;

	SDFSet ISculptable.SDFSet => SDFSet;

	GameObjectRef ISculptable.BasePlate => NoBasePlate;

	BaseNetworkable ISculptable.SculptEntity => this;

	public override bool OnRpcMessage(BasePlayer player, uint rpc, Message msg)
	{
		using (TimeWarning.New("SculptableRockCarving.OnRpcMessage"))
		{
			if (rpc == 4172597023u && (Object)(object)player != (Object)null)
			{
				Assert.IsTrue(player.isServer, "SV_RPC Message is using a clientside player!");
				if (Global.developer > 2)
				{
					Debug.Log((object)("SV_RPCMessage: " + ((object)player)?.ToString() + " - SV_ApplyDefaultSculpt"));
				}
				using (TimeWarning.New("SV_ApplyDefaultSculpt"))
				{
					using (TimeWarning.New("Conditions"))
					{
						if (!RPC_Server.CallsPerSecond.Test(4172597023u, "SV_ApplyDefaultSculpt", this, player, 3uL))
						{
							return true;
						}
					}
					try
					{
						using (TimeWarning.New("Call"))
						{
							RPCMessage msg2 = new RPCMessage
							{
								connection = msg.connection,
								player = player,
								read = msg.read
							};
							SV_ApplyDefaultSculpt(msg2);
						}
					}
					catch (Exception ex)
					{
						Debug.LogException(ex);
						player.Kick("RPC Error in SV_ApplyDefaultSculpt");
					}
				}
				return true;
			}
			if (rpc == 2116199780 && (Object)(object)player != (Object)null)
			{
				Assert.IsTrue(player.isServer, "SV_RPC Message is using a clientside player!");
				if (Global.developer > 2)
				{
					Debug.Log((object)("SV_RPCMessage: " + ((object)player)?.ToString() + " - SV_SendSculptUpdate"));
				}
				using (TimeWarning.New("SV_SendSculptUpdate"))
				{
					using (TimeWarning.New("Conditions"))
					{
						if (!RPC_Server.CallsPerSecond.Test(2116199780u, "SV_SendSculptUpdate", this, player, 1uL))
						{
							return true;
						}
					}
					try
					{
						using (TimeWarning.New("Call"))
						{
							RPCMessage msg3 = new RPCMessage
							{
								connection = msg.connection,
								player = player,
								read = msg.read
							};
							SV_SendSculptUpdate(msg3);
						}
					}
					catch (Exception ex2)
					{
						Debug.LogException(ex2);
						player.Kick("RPC Error in SV_SendSculptUpdate");
					}
				}
				return true;
			}
		}
		return base.OnRpcMessage(player, rpc, msg);
	}

	[RPC_Server]
	[RPC_Server.CallsPerSecond(1uL)]
	private void SV_SendSculptUpdate(RPCMessage msg)
	{
		if (msg.read.Length <= 655360 && msg.read.TemporaryBytesWithSize(out var buffer, out var size) && ServerApplySculpt(msg.player, new ArraySegment<byte>(buffer, 0, size)))
		{
			Analytics.Azure.OnUGCCreated(msg.player, this, "sculpture", size);
		}
	}

	[RPC_Server]
	[RPC_Server.CallsPerSecond(3uL)]
	private void SV_ApplyDefaultSculpt(RPCMessage msg)
	{
		if (msg.read.Length <= 655360 && msg.read.TemporaryBytesWithSize(out var buffer, out var size))
		{
			ServerApplyDefaultSculpt(msg.player, new ArraySegment<byte>(buffer, 0, size));
		}
	}

	internal bool ServerApplyDefaultSculpt(BasePlayer player, ArraySegment<byte> encoded)
	{
		if ((Object)(object)player == (Object)null || everCarved || OwnerID != player.userID)
		{
			return false;
		}
		return ServerApplySculpt(player, encoded);
	}

	internal bool ServerApplySculpt(BasePlayer player, ArraySegment<byte> encoded)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		if (!CanUpdateSculpture(player))
		{
			return false;
		}
		Item item = (GetParentEntity() as BasePlayer)?.inventory.FindBySubEntityID(net.ID);
		if (item == null || item.isBroken)
		{
			return false;
		}
		crc = FileStorage.server.Store(net.ID, 0uL, FileStorage.Type.sculpt, encoded.ToArray());
		everCarved = true;
		OwnerID = player.userID;
		return true;
	}

	internal byte[] ServerGetSculpt()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		return FileStorage.server.Get(net.ID, 0uL, crc);
	}

	internal bool FitsSculpt(byte[] encoded)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Sculpt val = SculptFormat.LoadDisposableSculptFromStorage(encoded);
			try
			{
				if (val?.data.Array == null)
				{
					return false;
				}
				return !HasSculptData || (val.bounds == Vector3Int.op_Implicit(GridResolution) && val.data.Count == sdfAsset.CellCount);
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal override void DoServerDestroy()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		base.DoServerDestroy();
		FileStorage.server.RemoveAll(net.ID);
	}

	public void ClearContent()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		FileStorage.server.RemoveAll(net.ID);
		crc = 0u;
	}

	Mesh IMarchingCubesTarget.GetLodMesh(int level)
	{
		return MeshForLod(level);
	}

	void IMarchingCubesTarget.OnRenderMeshesUpdated()
	{
	}

	public void ResetToDefault(SDFSet set)
	{
		set.ClearAllMods();
		set.Chunks[0].CopyFromByteArray(new ArraySegment<byte>(sdfAsset.DefaultField));
	}

	public bool CanUpdateSculpture(BasePlayer player, bool ignoreLock = false)
	{
		if ((Object)(object)player == (Object)null)
		{
			return false;
		}
		if (player.IsAdmin || player.IsDeveloper)
		{
			return true;
		}
		return (Object)(object)GetParentEntity() == (Object)(object)player;
	}

	public override void InitShared()
	{
		base.InitShared();
		if (isClient && !HasSculptData)
		{
			Debug.LogError((object)("[SCULPT] " + ShortPrefabName + " has no baked SculptSdfAsset"), (Object)(object)this);
		}
	}

	private void InitGrid()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		SDFSet.Init();
		SDFSet sDFSet = SDFSet;
		int3 zero = int3.zero;
		Vector3Int gridResolution = GridResolution;
		int x = gridResolution.x;
		gridResolution = GridResolution;
		int y = gridResolution.y;
		gridResolution = GridResolution;
		sDFSet.AddChunk(zero, new int3(x, y, gridResolution.z));
		SDFSet.SetCarveLimits(sdfAsset.ProtectionField, sdfAsset.DefaultField, sdfAsset.FloodFillSeed);
	}

	private Mesh MeshForLod(int lod)
	{
		if (lod == 0)
		{
			return generationMesh;
		}
		if (generationLodMeshes == null || lod > generationLodMeshes.Length)
		{
			return null;
		}
		return generationLodMeshes[lod - 1];
	}

	public override void Load(LoadInfo info)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		base.Load(info);
		if (isServer)
		{
			uint num = FileStorage.server.GetCrc(net.ID, 0uL);
			if (num != 0)
			{
				crc = num;
			}
		}
	}

	private bool PopulateFromEncodedData(byte[] encoded)
	{
		try
		{
			Sculpt val = SculptFormat.LoadDisposableSculptFromStorage(encoded);
			try
			{
				if (val?.data.Array == null || val.data.Count != sdfAsset.CellCount)
				{
					return false;
				}
				SDFSet.Chunks[0].CopyFromByteArray(val.data);
				return true;
			}
			finally
			{
				((IDisposable)val)?.Dispose();
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)$"[SCULPT] couldn't decode the carve of {this}: {ex.Message}");
			return false;
		}
	}

	private void EnqueueMarchingCubesUpdate()
	{
		MarchingCubesManager.Instance.Enqueue(this);
	}

	public override void DestroyShared()
	{
		base.DestroyShared();
		Dispose();
	}

	private void ReleaseGrid()
	{
		SDFSet.Dispose();
		DestroyChunks(SDFSet.Chunks);
		DestroyChunks(SDFSet.CensorChunks);
	}

	private static void DestroyChunks(List<SDFChunk> chunks)
	{
		if (chunks == null)
		{
			return;
		}
		foreach (SDFChunk chunk in chunks)
		{
			if (Object.op_Implicit((Object)(object)chunk))
			{
				Object.Destroy((Object)(object)((Component)chunk).gameObject);
			}
		}
		chunks.Clear();
	}

	public void Dispose()
	{
		if ((Object)(object)SDFSet != (Object)null)
		{
			ReleaseGrid();
		}
		if (Object.op_Implicit((Object)(object)generationMesh))
		{
			Object.Destroy((Object)(object)generationMesh);
		}
		generationMesh = null;
		if (generationLodMeshes == null)
		{
			return;
		}
		for (int i = 0; i < generationLodMeshes.Length; i++)
		{
			if (Object.op_Implicit((Object)(object)generationLodMeshes[i]))
			{
				Object.Destroy((Object)(object)generationLodMeshes[i]);
			}
		}
		generationLodMeshes = null;
	}

	protected override bool WriteSyncVar(byte id, NetWrite writer)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		switch (id)
		{
		case 0:
			if (Global.developer > 2)
			{
				NetworkableId iD = net.ID;
				Debug.Log((object)("SyncVar Writing: crc for " + ((object)iD/*cast due to constrained. prefix*/).ToString()));
			}
			SyncVarNetWrite(writer, __sync_crc);
			return true;
		case 1:
			if (Global.developer > 2)
			{
				NetworkableId iD = net.ID;
				Debug.Log((object)("SyncVar Writing: everCarved for " + ((object)iD/*cast due to constrained. prefix*/).ToString()));
			}
			SyncVarNetWrite(writer, __sync_everCarved);
			return true;
		default:
			return base.WriteSyncVar(id, writer);
		}
	}

	protected override bool OnSyncVar(byte id, NetRead reader, bool fromAutoSave = false)
	{
		switch (id)
		{
		case 0:
			try
			{
				_ = __sync_crc;
				uint _sync_crc = reader.UInt32();
				__sync_crc = _sync_crc;
			}
			catch (Exception ex2)
			{
				Debug.LogException(ex2);
			}
			return true;
		case 1:
			try
			{
				_ = __sync_everCarved;
				bool _sync_everCarved = reader.Bool();
				__sync_everCarved = _sync_everCarved;
			}
			catch (Exception ex)
			{
				Debug.LogException(ex);
			}
			return true;
		default:
			return base.OnSyncVar(id, reader, fromAutoSave);
		}
	}

	private byte __GetWeaverID(string propertyName)
	{
		if (!(propertyName == "crc"))
		{
			if (propertyName == "everCarved")
			{
				return 1;
			}
			return byte.MaxValue;
		}
		return 0;
	}

	protected override void WriteAutoSaveSyncVars(NetWrite writer)
	{
		base.WriteAutoSaveSyncVars(writer);
		WriteSyncVar(0, writer);
		WriteSyncVar(1, writer);
	}

	protected override void ReadAutoSaveSyncVars(NetRead reader)
	{
		base.ReadAutoSaveSyncVars(reader);
		OnSyncVar(0, reader, fromAutoSave: true);
		OnSyncVar(1, reader, fromAutoSave: true);
	}

	protected override bool AutoSaveSyncVars(SaveInfo save)
	{
		NetWrite netWrite = Net.sv.StartWrite();
		WriteAutoSaveSyncVars(netWrite);
		(byte[] Buffer, int Length) buffer = netWrite.GetBuffer();
		byte[] item = buffer.Buffer;
		int item2 = buffer.Length;
		byte[] array = _autosaveBuffer;
		if (array == null || array.Length < item2)
		{
			byte[] array2 = BaseEntity._autosaveBufferPool.Rent(item2);
			while (array == null || array.Length < item2)
			{
				byte[] array3 = Interlocked.CompareExchange(ref _autosaveBuffer, array2, array);
				if (array3 == array)
				{
					if (array3 != null)
					{
						BaseEntity._autosaveBufferPool.Return(array3);
					}
					array = array2;
					break;
				}
				array = array3;
			}
			if (array != array2)
			{
				BaseEntity._autosaveBufferPool.Return(array2);
			}
		}
		Buffer.BlockCopy(item, 0, array, 0, item2);
		save.msg.baseEntity.syncVars = array;
		Pool.Free<NetWrite>(ref netWrite);
		return true;
	}

	protected override bool AutoLoadSyncVars(LoadInfo load)
	{
		if (load.msg.baseEntity != null && load.msg.baseEntity.syncVars != null)
		{
			NetRead netRead = Pool.Get<NetRead>();
			netRead.Init(load.msg.baseEntity.syncVars.AsSpan());
			ReadAutoSaveSyncVars(netRead);
			Pool.Free<NetRead>(ref netRead);
		}
		return true;
	}

	protected override void ResetSyncVars()
	{
		base.ResetSyncVars();
		__sync_crc = 0u;
		__sync_everCarved = false;
	}

	protected override bool ShouldInvalidateCache(byte id)
	{
		return id switch
		{
			0 => true, 
			1 => true, 
			_ => base.ShouldInvalidateCache(id), 
		};
	}
}
