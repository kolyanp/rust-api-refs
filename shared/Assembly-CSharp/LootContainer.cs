using System;
using ConVar;
using Facepunch;
using Facepunch.Rust;
using Oxide.Core;
using ProtoBuf;
using Rust;
using Rust.Safety;
using UnityEngine;

public class LootContainer : StorageContainer, ILootContainer, IFoodSpoilPause
{
	public enum spawnType
	{
		GENERIC,
		PLAYER,
		TOWN,
		AIRDROP,
		CRASHSITE,
		ROADSIDE
	}

	[Serializable]
	public struct LootSpawnSlot
	{
		public LootSpawn definition;

		public int numberToSpawn;

		public float probability;

		public string onlyWithLoadoutNamed;

		public Era[] eras;
	}

	public bool destroyOnEmpty = true;

	public LootSpawn lootDefinition;

	public int maxDefinitionsToSpawn;

	public float minSecondsBetweenRefresh = 3600f;

	public float maxSecondsBetweenRefresh = 7200f;

	public bool initialLootSpawn = true;

	[Tooltip("Roll the loot table once per whole multiple of the game mode gather rate, so Softcore's 2x gives two rolls")]
	public bool scaleLootWithGatherRate;

	public float xpLootedScale = 1f;

	public float xpDestroyedScale = 1f;

	public bool BlockPlayerItemInput;

	[Tooltip("Dropped items spawn exactly at the drop position with no upward offset, scatter or velocity")]
	public bool dropAtExactPosition;

	[Tooltip("Food inside doesn't spoil until the container is first opened, or until it's dropped if it can't be opened")]
	public bool pauseFoodSpoilingUntilOpened;

	public int scrapAmount;

	public string deathStat = "";

	public LootSpawnSlot[] LootSpawnSlots;

	public spawnType SpawnType;

	public ClanScoreEventType clanScoreEventForFirstLooter = (ClanScoreEventType)(-1);

	[NonSerialized]
	public bool HasBeenLooted;

	[NonSerialized]
	public ulong FirstLooterId;

	private float timeAtLootCountdownStarted;

	private float currentLootCountdownLength;

	private bool isLootCountdownRunning;

	private bool isRestoringFromSave;

	private bool foodSpoilingStarted;

	private Action _actionSpawnLoot;

	public bool shouldRefreshContents
	{
		get
		{
			if (minSecondsBetweenRefresh > 0f)
			{
				return maxSecondsBetweenRefresh > 0f;
			}
			return false;
		}
	}

	private Action actionSpawnLoot => _actionSpawnLoot ?? (_actionSpawnLoot = SpawnLoot);

	public override bool ScatterDroppedItems => !dropAtExactPosition;

	private bool foodSpoilingPaused
	{
		get
		{
			if (pauseFoodSpoilingUntilOpened)
			{
				return !foodSpoilingStarted;
			}
			return false;
		}
	}

	public override void ResetState()
	{
		FirstLooterId = 0uL;
		timeAtLootCountdownStarted = 0f;
		currentLootCountdownLength = 0f;
		isLootCountdownRunning = false;
		isRestoringFromSave = false;
		foodSpoilingStarted = false;
		base.ResetState();
	}

	public static void FillLoot(ItemContainer inventory, LootSpawn lootDefinition, int maxDefinitionsToSpawn, LootSpawnSlot[] lootSpawnSlots)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		if (inventory == null)
		{
			return;
		}
		if (lootSpawnSlots != null && lootSpawnSlots.Length != 0)
		{
			for (int i = 0; i < lootSpawnSlots.Length; i++)
			{
				LootSpawnSlot lootSpawnSlot = lootSpawnSlots[i];
				if (lootSpawnSlot.eras != null && lootSpawnSlot.eras.Length != 0 && Array.IndexOf(lootSpawnSlot.eras, ConVar.Server.Era) == -1)
				{
					continue;
				}
				for (int j = 0; j < lootSpawnSlot.numberToSpawn; j++)
				{
					if (Random.Range(0f, 1f) <= lootSpawnSlot.probability)
					{
						lootSpawnSlot.definition.SpawnIntoContainer(inventory);
					}
				}
			}
		}
		else if ((Object)(object)lootDefinition != (Object)null)
		{
			for (int k = 0; k < maxDefinitionsToSpawn; k++)
			{
				lootDefinition.SpawnIntoContainer(inventory);
			}
		}
	}

	public override void PreServerLoad()
	{
		base.PreServerLoad();
		isRestoringFromSave = true;
	}

	public override void ServerInit()
	{
		base.ServerInit();
		if (initialLootSpawn && !isRestoringFromSave)
		{
			SpawnLoot();
		}
		if (BlockPlayerItemInput && !Application.isLoadingSave && inventory != null)
		{
			inventory.SetFlag(ItemContainer.Flag.NoItemInput, b: true);
		}
		using FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate);
		flagsUpdateScope.Set(Flags.Reserved6, PlayerInventory.IsBirthday());
	}

	public override void OnItemAddedOrRemoved(Item item, bool added, BasePlayer sourcePlayer)
	{
		base.OnItemAddedOrRemoved(item, added, sourcePlayer);
		if (!added)
		{
			HasBeenLooted = true;
		}
	}

	public override void Save(SaveInfo info)
	{
		base.Save(info);
		if (info.forDisk && (isLootCountdownRunning || foodSpoilingStarted))
		{
			info.msg.lootContainer = Pool.Get<LootContainer>();
			info.msg.lootContainer.openedSinceFullSpawn = foodSpoilingStarted;
			if (isLootCountdownRunning)
			{
				float num = info.cachedTime.Time - timeAtLootCountdownStarted;
				float countdownTimeRemaining = currentLootCountdownLength - num;
				info.msg.lootContainer.countdownTimeRemaining = countdownTimeRemaining;
			}
		}
	}

	public override void PostServerLoad()
	{
		base.PostServerLoad();
		if (BlockPlayerItemInput && inventory != null)
		{
			inventory.SetFlag(ItemContainer.Flag.NoItemInput, b: true);
		}
	}

	internal override void DoServerDestroy()
	{
		CancelLootRefreshCountdown();
		base.DoServerDestroy();
	}

	public ItemContainer GetInventory()
	{
		return inventory;
	}

	public virtual void SpawnLoot()
	{
		if (IsDestroyed)
		{
			return;
		}
		if (inventory == null)
		{
			Debug.Log((object)"CONTACT DEVELOPERS! LootContainer::PopulateLoot has null inventory!!!");
			return;
		}
		inventory.Clear();
		ItemManager.DoRemoves();
		if (Interface.CallHook("OnLootSpawn", this) == null)
		{
			int num = ((!scaleLootWithGatherRate) ? 1 : BaseGameMode.ScaleGatherAmount(1));
			for (int i = 0; i < num; i++)
			{
				PopulateLoot();
			}
			CancelLootRefreshCountdown();
			if (shouldRefreshContents)
			{
				StartLootRefreshCountdown();
			}
		}
	}

	private void StartLootRefreshCountdown(float? countdownLength = null)
	{
		CancelLootRefreshCountdown();
		timeAtLootCountdownStarted = Time.time;
		currentLootCountdownLength = ((!countdownLength.HasValue) ? Random.Range(minSecondsBetweenRefresh, maxSecondsBetweenRefresh) : countdownLength.Value);
		Invoke(actionSpawnLoot, currentLootCountdownLength);
		isLootCountdownRunning = true;
	}

	private void CancelLootRefreshCountdown()
	{
		if (IsInvoking(actionSpawnLoot))
		{
			CancelInvoke(actionSpawnLoot);
		}
		isLootCountdownRunning = false;
	}

	public float GetLootCountdownTimeRemaining()
	{
		if (!isLootCountdownRunning)
		{
			return -1f;
		}
		float num = Time.time - timeAtLootCountdownStarted;
		return Mathf.Max(0f, currentLootCountdownLength - num);
	}

	public int ScoreForRarity(Rarity rarity)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Expected I4, but got Unknown
		return (rarity - 1) switch
		{
			0 => 1, 
			1 => 2, 
			2 => 3, 
			3 => 4, 
			_ => 5000, 
		};
	}

	public virtual void PopulateLoot()
	{
		FillLoot(inventory, lootDefinition, maxDefinitionsToSpawn, LootSpawnSlots);
		if (SpawnType == spawnType.ROADSIDE || SpawnType == spawnType.TOWN)
		{
			foreach (Item item in inventory.itemList)
			{
				if (item.hasCondition)
				{
					item.condition = Random.Range(item.info.condition.foundCondition.fractionMin, item.info.condition.foundCondition.fractionMax) * item.info.condition.max;
				}
			}
		}
		GenerateScrap();
		HasBeenLooted = false;
		FirstLooterId = 0uL;
		foodSpoilingStarted = false;
	}

	public void GenerateScrap()
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		if (scrapAmount <= 0)
		{
			return;
		}
		int num = scrapAmount;
		if (num > 0)
		{
			Item item = ItemManager.Create(ItemManager.Items.Scrap, num, 0uL, isServerSide: true, 0uL);
			if (!item.MoveToContainer(inventory))
			{
				item.Drop(((Component)this).transform.position, GetInheritedDropVelocity());
			}
		}
	}

	public override void DropBonusItems(BaseEntity initiator, ItemContainer container)
	{
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		base.DropBonusItems(initiator, container);
		if ((Object)(object)initiator == (Object)null || container == null)
		{
			return;
		}
		BasePlayer basePlayer = initiator as BasePlayer;
		if ((Object)(object)basePlayer == (Object)null || scrapAmount <= 0 || !((Object)(object)ItemManager.Items.Scrap != (Object)null))
		{
			return;
		}
		float num = (((Object)(object)basePlayer.modifiers != (Object)null) ? (1f + basePlayer.modifiers.GetValue(Modifier.ModifierType.Scrap_Yield)) : 0f);
		if (!(num > 1f))
		{
			return;
		}
		float variableValue = basePlayer.modifiers.GetVariableValue(Modifier.ModifierType.Scrap_Yield, 0f);
		float num2 = Mathf.Max((float)scrapAmount * num - (float)scrapAmount, 0f);
		variableValue += num2;
		int num3 = 0;
		if (variableValue >= 1f)
		{
			num3 = (int)variableValue;
			variableValue -= (float)num3;
		}
		basePlayer.modifiers.SetVariableValue(Modifier.ModifierType.Scrap_Yield, variableValue);
		if (num3 > 0)
		{
			Item item = ItemManager.Create(ItemManager.Items.Scrap, num3, 0uL, isServerSide: true, 0uL);
			if (item != null && Interface.CallHook("OnBonusItemDrop", item, basePlayer, container) == null)
			{
				(item.Drop(GetDropPosition() + new Vector3(0f, 0.5f, 0f), GetInheritedDropVelocity()) as DroppedItem).DropReason = DroppedItem.DropReasonEnum.Loot;
				Interface.CallHook("OnBonusItemDropped", item, basePlayer, container);
			}
		}
	}

	public bool IsFoodSpoilingPaused(Item item)
	{
		return foodSpoilingPaused;
	}

	private void StartFoodSpoiling()
	{
		if (!foodSpoilingPaused)
		{
			return;
		}
		foodSpoilingStarted = true;
		if (inventory == null)
		{
			return;
		}
		foreach (Item item in inventory.itemList)
		{
			if (!((Object)(object)((Component)item.info).GetComponent<ItemModFoodSpoiling>() == (Object)null))
			{
				ItemModFoodSpoiling.foodSpoilItems.ResetElapsed(item);
				ItemModFoodSpoiling.FoodSpoilingWorkQueue.RefreshRefrigeration(item, out var _);
			}
		}
	}

	public override bool OnStartBeingLooted(BasePlayer player)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Invalid comparison between Unknown and I4
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		if (FirstLooterId == 0L && !player.isInvisible)
		{
			FirstLooterId = player.userID;
			Facepunch.Rust.Analytics.Azure.OnFirstLooted(this, player);
			if ((int)clanScoreEventForFirstLooter != -1)
			{
				player.AddClanScore(clanScoreEventForFirstLooter);
			}
			if (inventory != null && inventory.itemList != null)
			{
				foreach (Item item in inventory.itemList)
				{
					item?.SetItemOwnership(player, ItemOwnershipPhrases.LootedPhrase);
				}
			}
			if (GameInfo.HasAchievements)
			{
				string name = (player.IsInsideDeepSea() ? "STAT_LOOT_DEEPSEA" : "STAT_LOOT_MAINLAND");
				player?.stats.Add(name, 1);
			}
		}
		if (!base.OnStartBeingLooted(player))
		{
			return false;
		}
		StartFoodSpoiling();
		return true;
	}

	public override void PlayerStoppedLooting(BasePlayer player)
	{
		base.PlayerStoppedLooting(player);
		if (destroyOnEmpty && (inventory == null || inventory.itemList == null || inventory.itemList.Count == 0))
		{
			Kill(DestroyMode.Gib);
		}
	}

	public void RemoveMe()
	{
		Kill(DestroyMode.Gib);
	}

	public override bool ShouldDropItemsIndividually()
	{
		return true;
	}

	public override void DropItems(BaseEntity initiator = null)
	{
		if (initiator is BasePlayer player)
		{
			foreach (Item item in inventory.itemList)
			{
				item?.SetItemOwnership(player, ItemOwnershipPhrases.LootedPhrase);
			}
		}
		base.DropItems(initiator);
	}

	public override void OnDied(HitInfo info)
	{
		if (info != null)
		{
			Facepunch.Rust.Analytics.Azure.OnLootContainerDestroyed(this, info.InitiatorPlayer, info.Weapon);
		}
		base.OnDied(info);
		if (info != null && (Object)(object)info.InitiatorPlayer != (Object)null && !string.IsNullOrEmpty(deathStat))
		{
			info.InitiatorPlayer.stats.Add(deathStat, 1, Stats.Life);
		}
	}

	public override void Load(LoadInfo info)
	{
		base.Load(info);
		if (!info.fromDisk)
		{
			return;
		}
		foodSpoilingStarted = info.msg.lootContainer != null && info.msg.lootContainer.openedSinceFullSpawn;
		if (shouldRefreshContents)
		{
			if (info.msg.lootContainer != null)
			{
				StartLootRefreshCountdown(info.msg.lootContainer.countdownTimeRemaining);
			}
			else if (initialLootSpawn)
			{
				StartLootRefreshCountdown();
			}
		}
	}

	public override void OnAttacked(HitInfo info)
	{
		base.OnAttacked(info);
	}

	public override void InitShared()
	{
		base.InitShared();
	}

	public LootContainer()
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
	}
}
