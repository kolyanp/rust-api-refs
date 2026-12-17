using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using ConVar;
using Facepunch;
using Network;
using UnityEngine;

public class SculptableRock : BaseMelee, ISculptableRockDisplay
{
	[Header("Sculptable Rock")]
	[SerializeField]
	private MeshFilter[] worldMeshFilters;

	[SerializeField]
	private LODGroup worldLodGroup;

	private EntityRef<SculptableRockCarving> __sync_Carving;

	private static string SavedCarvePath => ConVar.Server.GetServerFolder("sculptablerocks");

	[Sync(Autosave = true)]
	public EntityRef<SculptableRockCarving> Carving
	{
		[CompilerGenerated]
		get
		{
			return __sync_Carving;
		}
		[CompilerGenerated]
		set
		{
			if (!IsSyncVarEqual(__sync_Carving, value))
			{
				__sync_Carving = value;
				byte nameID = __GetWeaverID("Carving");
				QueueSyncVar(nameID);
			}
		}
	}

	MeshFilter[] ISculptableRockDisplay.LodFilters => worldMeshFilters;

	LODGroup ISculptableRockDisplay.LodGroup => worldLodGroup;

	bool ISculptableRockDisplay.InWorldSpace => true;

	[ServerVar(ServerAdmin = true, Help = "Lists the carves saved with sculptablerock.savesculptable")]
	public static void ListSavedSculptables(ConsoleSystem.Arg arg)
	{
		BaseSculpture.ReplyWithSculptFiles(arg, SavedCarvePath, "Sculptable rocks");
	}

	[ServerVar(ServerAdmin = true, Help = "Saves the carve of the sculptable rock in your hands to a file: sculptablerock.savesculptable <name>")]
	public static void SaveSculptable(ConsoleSystem.Arg arg)
	{
		if (TryGetHeldCarving(arg, out var carving) && BaseSculpture.TryGetSculptFilePath(arg, SavedCarvePath, out var path))
		{
			byte[] array = carving.ServerGetSculpt();
			if (array == null)
			{
				arg.ReplyWith("[SCULPTING] The rock in your hands hasn't been carved, so there is nothing to save");
				return;
			}
			File.WriteAllBytes(path, array);
			arg.ReplyWith("[SCULPTING] Saved to " + path.Replace('\\', '/'));
		}
	}

	[ServerVar(ClientAdmin = true, Help = "Loads a saved carve onto the sculptable rock in your hands: sculptablerock.loadsculptable <name>")]
	public static void LoadSculptable(ConsoleSystem.Arg arg)
	{
		if (!TryGetHeldCarving(arg, out var carving) || !BaseSculpture.TryGetSculptFilePath(arg, SavedCarvePath, out var path))
		{
			return;
		}
		if (!File.Exists(path))
		{
			arg.ReplyWith("[SCULPTING] No saved carve at " + path.Replace('\\', '/') + ", see sculptablerock.listsavedsculptables");
			return;
		}
		if (new FileInfo(path).Length > 655360)
		{
			arg.ReplyWith("[SCULPTING] That file is too big to be a rock's carve");
			return;
		}
		byte[] array = File.ReadAllBytes(path);
		if (!carving.FitsSculpt(array))
		{
			arg.ReplyWith("[SCULPTING] That file isn't a carve of this kind of rock");
		}
		else if (!carving.ServerApplySculpt(ArgEx.Player(arg), new ArraySegment<byte>(array)))
		{
			arg.ReplyWith("[SCULPTING] The rock in your hands can't be carved right now");
		}
		else
		{
			arg.ReplyWith("[SCULPTING] Loaded " + Path.GetFileName(path) + " onto the rock in your hands");
		}
	}

	private static bool TryGetHeldCarving(ConsoleSystem.Arg arg, out SculptableRockCarving carving)
	{
		BasePlayer basePlayer = ArgEx.Player(arg);
		SculptableRock sculptableRock = (((Object)(object)basePlayer != (Object)null) ? (basePlayer.GetHeldEntity() as SculptableRock) : null);
		carving = (((Object)(object)sculptableRock != (Object)null) ? sculptableRock.Carving.Get(serverside: true) : null);
		if ((Object)(object)carving == (Object)null)
		{
			arg.ReplyWith("[SCULPTING] Hold a sculptable rock in your hands first");
		}
		return (Object)(object)carving != (Object)null;
	}

	void ISculptableRockDisplay.OnCarveShown()
	{
	}

	protected override bool WriteSyncVar(byte id, NetWrite writer)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		if (id == 0)
		{
			if (Global.developer > 2)
			{
				NetworkableId iD = net.ID;
				Debug.Log((object)("SyncVar Writing: Carving for " + ((object)iD/*cast due to constrained. prefix*/).ToString()));
			}
			SyncVarNetWrite(writer, __sync_Carving);
			return true;
		}
		return base.WriteSyncVar(id, writer);
	}

	protected override bool OnSyncVar(byte id, NetRead reader, bool fromAutoSave = false)
	{
		if (id == 0)
		{
			try
			{
				_ = __sync_Carving;
				EntityRef<SculptableRockCarving> _sync_Carving = NetworkReadEx.EntityRef<SculptableRockCarving>(reader);
				__sync_Carving = _sync_Carving;
			}
			catch (Exception ex)
			{
				Debug.LogException(ex);
			}
			return true;
		}
		return base.OnSyncVar(id, reader, fromAutoSave);
	}

	private byte __GetWeaverID(string propertyName)
	{
		if (propertyName == "Carving")
		{
			return 0;
		}
		return byte.MaxValue;
	}

	protected override void WriteAutoSaveSyncVars(NetWrite writer)
	{
		base.WriteAutoSaveSyncVars(writer);
		WriteSyncVar(0, writer);
	}

	protected override void ReadAutoSaveSyncVars(NetRead reader)
	{
		base.ReadAutoSaveSyncVars(reader);
		OnSyncVar(0, reader, fromAutoSave: true);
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
		__sync_Carving = default;
	}

	protected override bool ShouldInvalidateCache(byte id)
	{
		if (id == 0)
		{
			return true;
		}
		return base.ShouldInvalidateCache(id);
	}
}
