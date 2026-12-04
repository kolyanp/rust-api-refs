using System;
using System.Collections.Generic;
using ConVar;
using Facepunch;
using Oxide.Core;
using UnityEngine;

public class ServerBuildingManager : BuildingManager
{
	private static readonly Action<BuildingBlock, ServerBuildingManager, Building> _CheckMergeCallback = (BuildingBlock block, ServerBuildingManager manager, Building building) =>
	{
		if (block.buildingID != building.ID)
		{
			Building building2 = block.GetBuilding();
			if (building2 != null)
			{
				manager.Merge(building, building2);
			}
		}
	};

	private readonly List<DecayTickList> decayTickLists = new List<DecayTickList>();

	private TimeBudget decayBudget;

	private uint maxBuildingID;

	public void CheckSplit(DecayEntity ent)
	{
		if (ent.buildingID == 0)
		{
			return;
		}
		Building building = ent.GetBuilding();
		if (building != null)
		{
			List<BaseEntity.LinkPiece<BuildingBlock>> list = Pool.Get<List<BaseEntity.LinkPiece<BuildingBlock>>>();
			ent.EntityLinkSplit(list, onlyBuildingConnections: true);
			if (list.Count > 0)
			{
				Split(building, ent, list);
			}
			Pool.Free<BaseEntity.LinkPiece<BuildingBlock>>(ref list, true);
		}
	}

	private void Split(Building oldBuilding, DecayEntity removed, List<BaseEntity.LinkPiece<BuildingBlock>> pieces)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		List<Bounds> list = Pool.Get<List<Bounds>>();
		foreach (BaseEntity.LinkPiece<BuildingBlock> piece in pieces)
		{
			if (piece.entities.Count == 0)
			{
				continue;
			}
			uint num = NewBuildingID();
			Interface.CallHook("OnBuildingSplit", oldBuilding, num);
			OBB val = piece.entities[0].WorldSpaceBounds();
			Bounds bounds = val.ToBounds();
			foreach (BuildingBlock entity in piece.entities)
			{
				entity.AttachToBuilding(num);
				val = entity.WorldSpaceBounds();
				bounds.Encapsulate(val.ToBounds());
				EncapsulateColliders(entity, ref bounds);
			}
			list.Add(bounds);
		}
		SplitEntities(oldBuilding, removed, list);
		Pool.FreeUnmanaged<Bounds>(ref list);
	}

	private static void SplitEntities(Building oldBuilding, DecayEntity removed, List<Bounds> movedBounds)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		List<DecayEntity> list = Pool.Get<List<DecayEntity>>();
		Enumerator<DecayEntity> enumerator = oldBuilding.decayEntities.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				DecayEntity current = enumerator.Current;
				if (!(current is BuildingBlock) && !((Object)(object)current == (Object)(object)removed) && IsNearAny(current, movedBounds))
				{
					list.Add(current);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		foreach (DecayEntity item in list)
		{
			BuildingBlock nearbyBuildingBlock = item.GetNearbyBuildingBlock();
			uint num = ((item is ContainerCorpse || item.GetParentEntity() is ContainerCorpse) ? oldBuilding.ID : 0u);
			uint num2 = (Object.op_Implicit((Object)(object)nearbyBuildingBlock) ? nearbyBuildingBlock.buildingID : num);
			if (num2 != item.buildingID)
			{
				item.AttachToBuilding(num2);
			}
		}
		Pool.FreeUnmanaged<DecayEntity>(ref list);
	}

	private static void EncapsulateColliders(BuildingBlock block, ref Bounds bounds)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		List<Collider> list = Pool.Get<List<Collider>>();
		((Component)block).GetComponentsInChildren<Collider>(list);
		foreach (Collider item in list)
		{
			if (item.enabled)
			{
				bounds.Encapsulate(item.bounds);
			}
		}
		Pool.FreeUnmanaged<Collider>(ref list);
	}

	private static bool IsNearAny(DecayEntity entity, List<Bounds> movedBounds)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = entity.PivotPoint();
		float nearbyBuildingBlockRadius = entity.GetNearbyBuildingBlockRadius();
		foreach (Bounds movedBound in movedBounds)
		{
			Bounds current = movedBound;
			if (current.SqrDistance(val) <= nearbyBuildingBlockRadius * nearbyBuildingBlockRadius)
			{
				return true;
			}
		}
		return false;
	}

	public void CheckMerge(DecayEntity ent)
	{
		if (ent.buildingID != 0)
		{
			Building building = ent.GetBuilding();
			if (building != null)
			{
				ent.EntityLinkMessage(_CheckMergeCallback, this, building, onlyBuildingConnections: true);
			}
		}
	}

	private void Merge(Building building1, Building building2)
	{
		Interface.CallHook("OnBuildingMerge", this, building1, building2);
		while (building2.HasDecayEntities())
		{
			building2.decayEntities[0].AttachToBuilding(building1.ID);
		}
	}

	public void Cycle()
	{
		using (TimeWarning.New("StabilityCheckQueue"))
		{
			((ObjectWorkQueue<StabilityEntity>)StabilityEntity.stabilityCheckQueue).RunQueue((double)Stability.stabilityqueue);
		}
		RoomOcclusionManager.Cycle();
		using (TimeWarning.New("UpdateSurroundingsQueue"))
		{
			((ObjectWorkQueue<Bounds>)StabilityEntity.updateSurroundingsQueue).RunQueue((double)Stability.surroundingsqueue);
		}
		using (TimeWarning.New("UpdateSkinQueue"))
		{
			((ObjectWorkQueue<BuildingBlock>)BuildingBlock.updateSkinQueueServer).RunQueue(1.0);
		}
		using (TimeWarning.New("BuildingDecayTick"))
		{
			decayBudget.Start((double)ConVar.Decay.tick_budget_ms);
			for (int i = 0; i < decayTickLists.Count; i++)
			{
				decayTickLists[i].Tick(ref decayBudget);
			}
		}
		DrawPrivilegeGridDebug();
	}

	public void StartDecayTick(DecayEntity ent)
	{
		GetDecayTickList(ent).Add(ent);
	}

	public void StopDecayTick(DecayEntity ent)
	{
		GetDecayTickList(ent).Remove(ent);
	}

	private DecayTickList GetDecayTickList(DecayEntity ent)
	{
		float decayTickOverride = ent.GetDecayTickOverride();
		foreach (DecayTickList decayTickList2 in decayTickLists)
		{
			if (decayTickList2.TickOverride == decayTickOverride)
			{
				return decayTickList2;
			}
		}
		DecayTickList decayTickList = new DecayTickList(decayTickOverride);
		decayTickLists.Add(decayTickList);
		decayTickLists.Sort((DecayTickList a, DecayTickList b) => a.TickOrder.CompareTo(b.TickOrder));
		return decayTickList;
	}

	public uint NewBuildingID()
	{
		return ++maxBuildingID;
	}

	public void LoadBuildingID(uint id)
	{
		maxBuildingID = Mathx.Max(maxBuildingID, id);
	}

	protected override Building CreateBuilding(uint id)
	{
		return new Building
		{
			ID = id
		};
	}

	protected override void DisposeBuilding(ref Building building)
	{
		building = null;
	}
}
