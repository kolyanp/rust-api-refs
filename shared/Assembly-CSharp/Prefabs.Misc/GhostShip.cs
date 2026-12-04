using System.Collections;
using ConVar;
using UnityEngine;

namespace Prefabs.Misc;

public class GhostShip : JunkPileWater, IDeepSeaSpawner
{
	public GameObjectRef hackableLockedCratePrefab;

	public Transform[] crateSpawnPoints;

	public GameObjectRef mapMarkerPrefab;

	public BoatGroupSpawner boatGroupSpawner;

	private SpawnGroup[] _spawnGroups = new SpawnGroup[0];

	private BaseEntity spawnedMapMarker;

	protected override void StartTimeout()
	{
	}

	public override void ServerInit()
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		base.ServerInit();
		DeepSeaManager.ServerGhostShips.Add(this);
		if (mapMarkerPrefab.isValid)
		{
			spawnedMapMarker = gameManager.CreateEntity(mapMarkerPrefab.resourcePath, ((Component)this).transform.position, ((Component)this).transform.rotation);
			spawnedMapMarker.Spawn();
		}
		if (CollectionEx.IsEmpty(_spawnGroups))
		{
			GetAllSpawnGroups();
		}
	}

	internal override void DoServerDestroy()
	{
		base.DoServerDestroy();
		DeepSeaManager.ServerGhostShips.Remove(this);
		if ((Object)(object)spawnedMapMarker != (Object)null)
		{
			spawnedMapMarker.Kill();
		}
		spawnedMapMarker = null;
	}

	public void SpawnHackableLockedCrate()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		if (crateSpawnPoints != null)
		{
			Transform random = ArrayEx.GetRandom(crateSpawnPoints);
			if (!((Object)(object)random == (Object)null))
			{
				BaseEntity baseEntity = GameManager.server.CreateEntity(hackableLockedCratePrefab.resourcePath, random.position, random.rotation);
				baseEntity.Spawn();
				baseEntity.SetParent(this, worldPositionStays: true);
			}
		}
	}

	public override void OnEntityMessage(BaseEntity from, string msg)
	{
		if (from is HackableLockedCrate && msg == "HackingStarted")
		{
			boatGroupSpawner.SpawnBoatGroup(BoatAI.AILoadMode.KillBoat);
		}
	}

	public override bool ShouldJunkpileBeDestroyedBy(PlayerBoat boat)
	{
		return false;
	}

	public IEnumerator TriggerSpawnGroups()
	{
		SpawnGroup[] spawnGroups = _spawnGroups;
		foreach (SpawnGroup spawnGroup in spawnGroups)
		{
			bool flag = DeepSeaManager.IsRespawnVariant(spawnGroup);
			DeepSeaManager.ApplyPopulationScale(spawnGroup, flag ? DeepSea.loot_respawn_scale : DeepSea.loot_scale);
			if (!flag && (!spawnGroup.HasSpawnedAny() || !spawnGroup.wantsInitialSpawn))
			{
				spawnGroup.Spawn();
				yield return (object)new WaitForSeconds(DeepSea.spawngroups_spawninterval);
			}
		}
	}

	public void GetAllSpawnGroups()
	{
		_spawnGroups = ((Component)this).GetComponentsInChildren<SpawnGroup>();
	}

	public override bool ShouldChildrenInheritNetworkGroup()
	{
		return false;
	}

	private void OnDrawGizmos()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		if (crateSpawnPoints == null)
		{
			return;
		}
		Transform[] array = crateSpawnPoints;
		foreach (Transform val in array)
		{
			if (!((Object)(object)val == (Object)null))
			{
				Gizmos.color = Color.yellow;
				Gizmos.DrawSphere(val.position, 0.1f);
			}
		}
	}
}
