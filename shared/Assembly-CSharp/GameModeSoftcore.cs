using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using ConVar;
using Facepunch;
using Network;
using Rust;
using UnityEngine;

public class GameModeSoftcore : GameModeVanilla
{
	public GameObjectRef reclaimManagerPrefab;

	public const Flags Flag_RaidWindowOpen = Flags.Reserved4;

	public SoundDefinition raidWindowOpenSound;

	public SoundDefinition raidWindowCloseSound;

	[ServerVar]
	public static bool allow_tc_corpse_no_building = true;

	[ServerVar(Help = "(Generated) Fraction of belt slot items that are preserved in a softcore death reclaim backpack; default 0.5 (50%)")]
	public static float reclaim_fraction_belt = 0.5f;

	[ServerVar(Help = "(Generated) Fraction of clothing/armour items that are preserved in a softcore death reclaim backpack; default 1.0 (100%)")]
	public static float reclaim_fraction_wear = 1f;

	[ServerVar(Help = "(Generated) Fraction of main inventory items preserved in a softcore death reclaim backpack; default 0.5 (50%)")]
	public static float reclaim_fraction_main = 0.5f;

	[ServerVar(Help = "(Generated) When enabled, items are kept in a reclaim backpack even if the player died by suicide (F1 kill)")]
	public static bool reclaim_suicide = false;

	[ServerVar(Help = "(Generated) When enabled, items are kept in a reclaim backpack even if the player died while inside their own authorised base")]
	public static bool reclaim_building_auth = false;

	[ServerVar(Saved = true, ShowInAdminUI = true, Help = "(Generated) Global multiplier for resources gathered in Softcore mode from ores, trees, logs, wild plants and animals; 1.0 = default, 2.0 = double yield")]
	public static float gather_rate = 2f;

	private static string[] StartingItems = new string[5] { "rock", "torch", "cakefiveyear", "partyhat", "snowball" };

	private static ItemDefinition[] StartingItemDefs = null;

	private ulong __sync_RaidWindowNextChangeAt;

	[Sync(Pack = false, Autosave = true)]
	public ulong RaidWindowNextChangeAt
	{
		[CompilerGenerated]
		get
		{
			return __sync_RaidWindowNextChangeAt;
		}
		[CompilerGenerated]
		set
		{
			if (!IsSyncVarEqual(__sync_RaidWindowNextChangeAt, value))
			{
				__sync_RaidWindowNextChangeAt = value;
				byte nameID = __GetWeaverID("RaidWindowNextChangeAt");
				SV_SyncVarSend(nameID);
			}
		}
	}

	protected override void OnCreated()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		base.OnCreated();
		SingletonComponent<ServerMgr>.Instance.CreateImportantEntity<ReclaimManager>(reclaimManagerPrefab.resourcePath);
		Invoke(UpdateRaidWindow, 1f);
	}

	public override void OnFlagsChanged(Flags old, Flags next)
	{
		base.OnFlagsChanged(old, next);
	}

	protected override int ApplyGatherRate(int amount)
	{
		if (amount <= 0)
		{
			return amount;
		}
		return Mathf.Max(1, Mathf.RoundToInt((float)amount * Mathf.Max(0f, gather_rate)));
	}

	public void UpdateRaidWindow()
	{
		CancelInvoke(UpdateRaidWindow);
		bool flag = Softcore.raidwindow_enabled && RaidWindow.IsWindowOpenNow();
		ulong num = (ulong)(Softcore.raidwindow_enabled ? RaidWindow.NextChangeUnixUtc() : 0);
		if (flag != HasFlag(Flags.Reserved4) || num != RaidWindowNextChangeAt)
		{
			RaidWindowNextChangeAt = num;
			SetFlagLocal(Flags.Reserved4, flag);
			SendNetworkUpdate();
			BuildingPrivlidge.RefreshAllRaidStatus();
		}
		Invoke(UpdateRaidWindow, Mathf.Clamp((float)RaidWindow.SecondsUntilNextChange(), 1f, 30f));
	}

	public void ReturnItemsTo(List<Item> source, ItemContainer itemContainer)
	{
		foreach (Item item in source)
		{
			item.MoveToContainer(itemContainer);
		}
	}

	public override void OnPlayerDeath(BasePlayer instigator, BasePlayer victim, HitInfo deathInfo = null)
	{
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_031c: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)victim != (Object)null && (victim.IsInTutorial || (victim.net != null && victim.net.group != null && victim.net.group.restricted) || (deathInfo != null && deathInfo.damageTypes.GetMajorityDamageType() == DamageType.Suicide && !victim.IsWounded() && !reclaim_suicide)))
		{
			return;
		}
		if ((Object)(object)victim != (Object)null && !victim.IsNpc && !victim.IsInTutorial)
		{
			if (!reclaim_building_auth)
			{
				BuildingPrivlidge buildingPrivilege = victim.GetBuildingPrivilege();
				if ((Object)(object)buildingPrivilege != (Object)null && buildingPrivilege.IsAuthed(victim))
				{
					return;
				}
			}
			SetInventoryLocked(victim, wantsLocked: false);
			if ((Object)(object)ReclaimManager.instance == (Object)null)
			{
				Debug.LogWarning((object)"No reclaim manage for softcore");
				return;
			}
			List<Item> list = Pool.Get<List<Item>>();
			List<Item> list2 = Pool.Get<List<Item>>();
			List<Item> list3 = Pool.Get<List<Item>>();
			List<Item> list4 = Pool.Get<List<Item>>();
			List<Item> list5 = Pool.Get<List<Item>>();
			List<Item> list6 = Pool.Get<List<Item>>();
			List<Item> list7 = Pool.Get<List<Item>>();
			List<Item> list8 = Pool.Get<List<Item>>();
			if (StartingItemDefs == null)
			{
				StartingItemDefs = new ItemDefinition[StartingItems.Length];
				for (int i = 0; i < StartingItems.Length; i++)
				{
					StartingItemDefs[i] = ItemManager.FindItemDefinition(StartingItems[i]);
				}
			}
			victim.inventory.containerBelt.RemoveItemsFromContainer(list5, StartingItemDefs);
			victim.inventory.containerMain.RemoveItemsFromContainer(list7, StartingItemDefs);
			victim.inventory.containerWear.RemoveItemsFromContainer(list6, StartingItemDefs);
			victim.inventory.containerBelt.RemoveFractionOfContainer(list, 1f - reclaim_fraction_belt);
			victim.inventory.containerMain.RemoveFractionOfContainer(list3, 1f - reclaim_fraction_main);
			Item backpackWithInventory = victim.inventory.GetBackpackWithInventory();
			if (backpackWithInventory != null)
			{
				backpackWithInventory.contents.RemoveItemsFromContainer(list8, StartingItemDefs);
				backpackWithInventory.contents.RemoveFractionOfContainer(list4, 1f - reclaim_fraction_main);
				if (list4.Count > 0)
				{
					backpackWithInventory.contents.MergeAllStacks();
				}
				ReturnItemsTo(list8, backpackWithInventory.contents);
			}
			victim.inventory.containerWear.RemoveFractionOfContainer(list2, 1f - reclaim_fraction_wear);
			if (list.Count > 0 || list2.Count > 0 || list3.Count > 0)
			{
				ReclaimManager.instance.AddPlayerReclaim(victim.userID, list, list2, list3, list4);
			}
			ReturnItemsTo(list5, victim.inventory.containerBelt);
			ReturnItemsTo(list7, victim.inventory.containerMain);
			ReturnItemsTo(list6, victim.inventory.containerWear);
			if (backpackWithInventory != null && list2.Contains(backpackWithInventory))
			{
				victim.inventory.containerMain.MergeAllStacks();
				backpackWithInventory.contents.MoveAllItems(victim.inventory.containerMain);
				backpackWithInventory.contents.MoveAllItems(victim.inventory.containerBelt);
				if (backpackWithInventory.contents.itemList.Count > 0)
				{
					backpackWithInventory.contents.Drop(ReclaimManager.ReclaimCorpsePrefab, victim.GetDropPosition(), ((Component)victim).transform.rotation, 0f);
				}
			}
			Pool.Free<Item>(ref list, false);
			Pool.Free<Item>(ref list2, false);
			Pool.Free<Item>(ref list3, false);
			Pool.Free<Item>(ref list4, false);
			Pool.Free<Item>(ref list5, false);
			Pool.Free<Item>(ref list6, false);
			Pool.Free<Item>(ref list7, false);
			Pool.Free<Item>(ref list8, false);
		}
		base.OnPlayerDeath(instigator, victim, deathInfo);
	}

	public override void OnPlayerRespawn(BasePlayer player)
	{
		base.OnPlayerRespawn(player);
		if (!((Object)(object)ReclaimManager.instance == (Object)null))
		{
			ReclaimManager.instance.GetReclaim(player.userID)?.GiveToPlayer(player);
		}
	}

	public override PooledList<SleepingBag> FindSleepingBagsForPlayer(ulong playerID, bool ignoreTimers)
	{
		return SleepingBag.FindForPlayer(playerID, ignoreTimers);
	}

	public override float CorpseRemovalTime(BaseCorpse corpse)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		foreach (MonumentInfo monument in TerrainMeta.Path.Monuments)
		{
			if ((Object)(object)monument != (Object)null && monument.IsSafeZone && monument.Bounds.Contains(((Component)corpse).transform.position))
			{
				return 30f;
			}
		}
		return ConVar.Server.corpsedespawn;
	}

	public void SetInventoryLocked(BasePlayer player, bool wantsLocked)
	{
		player.inventory.containerMain.SetLocked(wantsLocked);
		player.inventory.containerBelt.SetLocked(wantsLocked);
		player.inventory.containerWear.SetLocked(wantsLocked);
	}

	public override void OnPlayerWounded(BasePlayer instigator, BasePlayer victim, HitInfo info)
	{
		base.OnPlayerWounded(instigator, victim, info);
		SetInventoryLocked(victim, wantsLocked: true);
	}

	public override void OnPlayerRevived(BasePlayer instigator, BasePlayer victim)
	{
		if (!victim.IsRestrained)
		{
			SetInventoryLocked(victim, wantsLocked: false);
		}
		base.OnPlayerRevived(instigator, victim);
	}

	public override PlayerInventory.CanMoveFromResponse CanMoveItemsFrom(PlayerInventory inv, BaseEntity source, Item item)
	{
		if (item.parent != null && item.parent.HasFlag(ItemContainer.Flag.IsPlayer))
		{
			return new PlayerInventory.CanMoveFromResponse(!item.parent.IsLocked(), PlayerInventoryErrors.InventoryLockedError);
		}
		return base.CanMoveItemsFrom(inv, source, item);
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
				Debug.Log((object)("SyncVar Writing: RaidWindowNextChangeAt for " + ((object)iD/*cast due to constrained. prefix*/).ToString()));
			}
			SyncVarNetWrite(writer, __sync_RaidWindowNextChangeAt);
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
				_ = __sync_RaidWindowNextChangeAt;
				ulong _sync_RaidWindowNextChangeAt = reader.UInt64();
				__sync_RaidWindowNextChangeAt = _sync_RaidWindowNextChangeAt;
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
		if (propertyName == "RaidWindowNextChangeAt")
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
		__sync_RaidWindowNextChangeAt = 0uL;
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
