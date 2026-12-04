using System.Collections.Generic;
using ConVar;
using UnityEngine;

public class NPCDoorTriggerBox : MonoBehaviour
{
	private Door door;

	private static int playerServerLayer = -1;

	public static SparseGrid<NPCDoorTriggerBox> AllDoors = new SparseGrid<NPCDoorTriggerBox>();

	private const float NearCellSize = 8f;

	private static Dictionary<long, int> nearCells = new Dictionary<long, int>();

	private Vector3 registeredAt;

	private bool registered;

	private static float Reach => AI.npc_door_trigger_size * 2f;

	private static long NearCellKey(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	public static bool AnyNear(Vector3 position)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		if (nearCells.Count == 0)
		{
			return false;
		}
		if (Reach > 8f)
		{
			return true;
		}
		return nearCells.ContainsKey(NearCellKey(Mathf.FloorToInt(position.x / 8f), Mathf.FloorToInt(position.z / 8f)));
	}

	public static void Register(Vector3 position, NPCDoorTriggerBox trigger)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		AllDoors.Add(position, trigger);
		CountNear(position, 1);
	}

	public static void Unregister(Vector3 position, NPCDoorTriggerBox trigger)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		AllDoors.Remove(position, trigger);
		CountNear(position, -1);
	}

	private static void CountNear(Vector3 position, int change)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		int num = Mathf.FloorToInt(position.x / 8f);
		int num2 = Mathf.FloorToInt(position.z / 8f);
		for (int i = num - 1; i <= num + 1; i++)
		{
			for (int j = num2 - 1; j <= num2 + 1; j++)
			{
				long key = NearCellKey(i, j);
				nearCells.TryGetValue(key, out var value);
				if (value + change > 0)
				{
					nearCells[key] = value + change;
				}
				else
				{
					nearCells.Remove(key);
				}
			}
		}
	}

	public void Setup(Door d)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		door = d;
		((Component)this).transform.SetParent(((Component)door).transform, false);
		((Component)this).gameObject.layer = 18;
		BoxCollider val = ((Component)this).gameObject.AddComponent<BoxCollider>();
		((Collider)val).isTrigger = true;
		val.center = Vector3.zero;
		val.size = Vector3.one * AI.npc_door_trigger_size;
		registeredAt = ((Component)this).transform.position;
		registered = true;
		Register(registeredAt, this);
	}

	private void OnDestroy()
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if (registered)
		{
			Unregister(registeredAt, this);
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if ((Object)(object)door == (Object)null || door.isClient || door.IsLocked() || (!door.isSecurityDoor && door.IsOpen()) || (door.isSecurityDoor && !door.IsOpen()))
		{
			return;
		}
		if (playerServerLayer < 0)
		{
			playerServerLayer = LayerMask.NameToLayer("Player (Server)");
		}
		if ((((Component)other).gameObject.layer & playerServerLayer) > 0)
		{
			BasePlayer component = ((Component)other).gameObject.GetComponent<BasePlayer>();
			if ((Object)(object)component != (Object)null && component.IsNpc && !door.isSecurityDoor)
			{
				door.SetOpen(open: true);
			}
		}
	}

	public bool TryOpenDoorFor(BaseEntity entity)
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)door == (Object)null || door.isClient || door.IsLocked() || door.IsOpen() || door.isSecurityDoor)
		{
			return false;
		}
		if (Vector3.Distance(((Component)entity).transform.position, ((Component)this).transform.position) > Reach)
		{
			return false;
		}
		door.SetOpen(open: true);
		return true;
	}
}
