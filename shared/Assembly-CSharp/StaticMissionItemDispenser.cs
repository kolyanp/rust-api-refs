using UnityEngine;

public class StaticMissionItemDispenser : StorageContainer
{
	private const float MINIMUM_PROXIMITY_TO_OBJECTIVE = 3f;

	private const float MINIMUM_PROXIMITY_TO_OBJECTIVE_SQR = 9f;

	public override void InitShared()
	{
		base.InitShared();
		onlyOneUser = true;
	}

	public override void ServerInit()
	{
		base.ServerInit();
		if (inventory != null)
		{
			inventory.SetFlag(ItemContainer.Flag.NoItemInput, b: true);
		}
	}

	public override bool CanBeLooted(BasePlayer player)
	{
		if (base.CanBeLooted(player))
		{
			return HasValidMission(player);
		}
		return false;
	}

	public override bool PlayerOpenLoot(BasePlayer player, string panelToOpen = "", bool doPositionChecks = true)
	{
		if (!base.PlayerOpenLoot(player, panelToOpen, doPositionChecks))
		{
			return false;
		}
		if (HasValidMission(player, out var _, out var _, out var activeObjective))
		{
			inventory.Clear();
			inventory.AddItem(activeObjective.targetItem, activeObjective.targetItemAmount, 0uL);
			player.inventory.loot.SendImmediate();
		}
		return true;
	}

	public override void PlayerStoppedLooting(BasePlayer player)
	{
		if (HasValidMission(player, out var activeMissionInstance, out var activeObjectiveIndex, out var activeObjective) && inventory.GetAmount(activeObjective.targetItem.itemid) < activeObjective.targetItemAmount)
		{
			activeObjective.SoftCompleteObjective(activeObjectiveIndex, activeMissionInstance, player);
		}
		inventory.Clear();
		base.PlayerStoppedLooting(player);
	}

	private bool HasValidMission(BasePlayer player)
	{
		BaseMission.MissionInstance activeMissionInstance;
		int activeObjectiveIndex;
		MissionObjective_AcquireItem activeObjective;
		return HasValidMission(player, out activeMissionInstance, out activeObjectiveIndex, out activeObjective);
	}

	private bool HasValidMission(BasePlayer player, out BaseMission.MissionInstance activeMissionInstance, out int activeObjectiveIndex, out MissionObjective_AcquireItem activeObjective)
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		activeMissionInstance = null;
		activeObjectiveIndex = -1;
		activeObjective = null;
		if ((Object)(object)player == (Object)null)
		{
			return false;
		}
		if (!player.TryGetActiveMissionInstance(out activeMissionInstance))
		{
			return false;
		}
		BaseMission mission = activeMissionInstance.GetMission();
		int count = activeMissionInstance.objectiveStatuses.Count;
		int num = mission.objectives.Length;
		if (count != num)
		{
			Debug.LogError((object)$"Mission instance for mission {((Object)mission).name} contains data for {count} objectives but mission has {num} objectives", (Object)(object)mission);
			return false;
		}
		for (int i = 0; i < activeMissionInstance.objectiveStatuses.Count; i++)
		{
			BaseMission.MissionInstance.ObjectiveStatus objectiveStatus = activeMissionInstance.objectiveStatuses[i];
			if (objectiveStatus.IsObjectiveActive() && !objectiveStatus.softCompleted && mission.objectives[i].Get() is MissionObjective_AcquireItem missionObjective_AcquireItem && !string.IsNullOrEmpty(missionObjective_AcquireItem.position))
			{
				if (isServer && (!activeMissionInstance.missionPoints.TryGetValue(missionObjective_AcquireItem.position, out var value) || Vector3.SqrMagnitude(value - ((Component)this).transform.position) > 9f))
				{
					return false;
				}
				activeObjectiveIndex = i;
				activeObjective = missionObjective_AcquireItem;
				return true;
			}
		}
		return false;
	}
}
