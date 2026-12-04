using UnityEngine;

namespace ConVar;

[Factory("tree")]
public class Tree : ConsoleSystem
{
	[ReplicatedVar(Default = "0.12")]
	[Help("extra aim forgiveness radius in meters, applied when a melee swing narrowly misses a thin tree, 0 to disable")]
	public static float hit_forgiveness = 0.12f;

	[ReplicatedVar(Default = "0.15")]
	[Help("only trunks with a radius in meters at or below this are given melee aim forgiveness, sized to cover tiny and small trees only")]
	public static float hit_forgiveness_max_trunk = 0.15f;

	[ServerVar(Help = "(Generated) When enabled, tree harvest events are broadcast to all connected clients, not just nearby players; useful for testing tree sync across the network")]
	public static bool global_broadcast = false;

	[ServerVar(Help = "(Generated) When enabled, trees use a simplified capsule collider instead of the full mesh collider, reducing physics CPU cost at the expense of collision accuracy")]
	public static bool simplified_collider = false;

	[ServerVar(Help = "Spawns a tree where you're looking with all of its tree additions (eg. apples on oak_e) instead of rolling treeAdditionSpawnChance; args: [prefab name, default oak_e]")]
	public static string spawn_with_additions(string name = "oak_e")
	{
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		BasePlayer basePlayer = ArgEx.Player(ConsoleSystem.CurrentArgs);
		if ((Object)(object)basePlayer == (Object)null)
		{
			return "spawn_with_additions has to be run by a player - it spawns the tree wherever you're looking";
		}
		Entity.EntitySpawnRequest spawnEntityFromName = Entity.GetSpawnEntityFromName(name);
		if (!spawnEntityFromName.Valid)
		{
			return spawnEntityFromName.Error;
		}
		GameObject val = GameManager.server.FindPrefab(spawnEntityFromName.PrefabName);
		if ((Object)(object)((val != null) ? val.GetComponent<TreeEntity>() : null) == (Object)null)
		{
			return "\"" + name + "\" isn't a tree";
		}
		RaycastHit val2 = default;
		if (!Physics.Raycast(basePlayer.eyes.HeadRay(), ref val2, 100f, 1218652417, (QueryTriggerInteraction)1))
		{
			return "Nothing to place the tree on - look at the ground and try again";
		}
		TreeEntity treeEntity = (TreeEntity)GameManager.server.CreateEntity(spawnEntityFromName.PrefabName, val2.point, Quaternion.identity);
		treeEntity.treeAdditionSpawnChance = 1f;
		treeEntity.Spawn();
		return $"spawned {treeEntity} at {val2.point}";
	}
}
