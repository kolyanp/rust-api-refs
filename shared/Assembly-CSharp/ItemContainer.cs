using System;
using System.Collections.Generic;
using System.Linq;
using ConVar;
using Development.Attributes;
using Facepunch;
using Network;
using Oxide.Core;
using ProtoBuf;
using Rust;
using UnityEngine;
using UnityEngine.Assertions;

public sealed class ItemContainer : IAmmoContainer, IPooled
{
	[Flags]
	public enum Flag
	{
		IsPlayer = 1,
		Clothing = 2,
		Belt = 4,
		SingleType = 8,
		IsLocked = 0x10,
		ShowSlotsOnIcon = 0x20,
		NoBrokenItems = 0x40,
		NoItemInput = 0x80,
		ContentsHidden = 0x100,
		IsArmor = 0x200,
		DroppedItemContainer = 0x400
	}

	[Flags]
	public enum ContentsType
	{
		Generic = 1,
		Liquid = 2
	}

	public enum LimitStack
	{
		None,
		Existing,
		All
	}

	public enum CanAcceptResult
	{
		CanAccept,
		CannotAccept,
		CannotAcceptRightNow
	}

	public const int BackpackWearSlotIndex = 7;

	public Flag flags;

	public ContentsType allowedContents;

	public ItemDefinition[] onlyAllowedItems;

	public HashSet<ItemDefinition> blockedItems;

	public List<ItemSlot> availableSlots = new List<ItemSlot>();

	public int capacity = 2;

	public ItemContainerId uid;

	public bool dirty;

	public List<Item> itemList = new List<Item>();

	public float temperature = 15f;

	public Item parent;

	public BasePlayer playerOwner;

	public BaseEntity entityOwner;

	public bool isServer;

	public int maxStackSize;

	public bool allowItemsToIncreaseToMaxStackSize;

	public int containerVolume;

	public Func<BasePlayer, Item, int, bool> canAcceptItem;

	public Func<Item, int, bool> slotIsReserved;

	public Action<Item, bool, BasePlayer> onItemAddedRemoved;

	public Action<Item, int, int, BasePlayer> onItemPositionChanged;

	public Action<Item, ItemContainer, bool, BasePlayer> onItemContentsChanged;

	public Action<Item, int, BasePlayer> onItemAddedToStack;

	public Action<Item, int, BasePlayer> onItemRemovedFromStack;

	public Action<Item, BasePlayer> onPreItemRemove;

	public Action<Item, float> onItemRadiationChanged;

	public Action<Item, Item> onItemParentChanged;

	private ListHashSet<Item> itemsWithOnCycle;

	public bool HasAvailableSlotsDefined => !CollectionEx.IsEmpty(availableSlots);

	public bool HasLimitedAllowedItems
	{
		get
		{
			if (onlyAllowedItems != null)
			{
				return onlyAllowedItems.Length != 0;
			}
			return false;
		}
	}

	public Vector3 dropPosition
	{
		get
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			if (Object.op_Implicit((Object)(object)playerOwner))
			{
				return playerOwner.GetDropPosition();
			}
			if (Object.op_Implicit((Object)(object)entityOwner))
			{
				return entityOwner.GetDropPosition();
			}
			if (parent != null)
			{
				BaseEntity worldEntity = parent.GetWorldEntity();
				if ((Object)(object)worldEntity != (Object)null)
				{
					return worldEntity.GetDropPosition();
				}
			}
			Debug.LogWarning((object)"ItemContainer.dropPosition dropped through");
			return Vector3.zero;
		}
	}

	public Vector3 dropVelocity
	{
		get
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			if (Object.op_Implicit((Object)(object)playerOwner))
			{
				return playerOwner.GetDropVelocity();
			}
			if (Object.op_Implicit((Object)(object)entityOwner))
			{
				return entityOwner.GetDropVelocity();
			}
			if (parent != null)
			{
				BaseEntity worldEntity = parent.GetWorldEntity();
				if ((Object)(object)worldEntity != (Object)null)
				{
					return worldEntity.GetDropVelocity();
				}
			}
			Debug.LogWarning((object)"ItemContainer.dropVelocity dropped through");
			return Vector3.zero;
		}
	}

	public int OnCycleCount => itemsWithOnCycle?.Count ?? 0;

	public event Action onDirty;

	public void UpdateAvailableSlots(List<ItemSlot> newSlots)
	{
		availableSlots.Clear();
		if (newSlots != null)
		{
			availableSlots.AddRange(newSlots);
		}
	}

	public bool HasFlag(Flag f)
	{
		return (flags & f) == f;
	}

	public void SetFlag(Flag f, bool b)
	{
		if (b)
		{
			flags |= f;
		}
		else
		{
			flags &= ~f;
		}
	}

	public bool IsLocked()
	{
		return HasFlag(Flag.IsLocked);
	}

	public bool PlayerItemInputBlocked()
	{
		if (HasFlag(Flag.NoItemInput))
		{
			return !ConVar.Server.bypassiteminputrestriction;
		}
		return false;
	}

	void IPooled.EnterPool()
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		flags = (Flag)0;
		allowedContents = (ContentsType)0;
		onlyAllowedItems = null;
		blockedItems = null;
		availableSlots.Clear();
		capacity = 2;
		if (uid.IsValid && Net.sv != null)
		{
			Net.sv.ReturnUID(uid.Value);
		}
		uid = default;
		temperature = 15f;
		parent = null;
		playerOwner = null;
		entityOwner = null;
		isServer = false;
		maxStackSize = 0;
		containerVolume = 0;
		onDirty = null;
		canAcceptItem = null;
		slotIsReserved = null;
		onItemAddedRemoved = null;
		onItemContentsChanged = null;
		onItemAddedToStack = null;
		onItemRemovedFromStack = null;
		onPreItemRemove = null;
		onItemRadiationChanged = null;
		onItemParentChanged = null;
		Clear();
		dirty = false;
	}

	void IPooled.LeavePool()
	{
	}

	public float GetTemperature(int slot)
	{
		if (entityOwner is BaseOven baseOven)
		{
			return baseOven.GetTemperature(slot);
		}
		return temperature;
	}

	public void ServerInitialize(Item parentItem, int iMaxCapacity)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		parent = parentItem;
		capacity = iMaxCapacity;
		uid = default;
		isServer = true;
		if (allowedContents == 0)
		{
			allowedContents = ContentsType.Generic;
		}
		onItemRadiationChanged = (Action<Item, float>)Delegate.Combine(onItemRadiationChanged, new Action<Item, float>(BubbleUpRadiationChanged));
		MarkDirty();
	}

	public void GiveUID()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		Assert.IsTrue(!uid.IsValid, "Calling GiveUID - but already has a uid!");
		uid = new ItemContainerId(Net.sv.TakeUID());
	}

	public void MarkDirty()
	{
		dirty = true;
		if ((Object)(object)entityOwner != (Object)null)
		{
			entityOwner.InvalidateNetworkCache();
		}
		if ((Object)(object)playerOwner != (Object)null)
		{
			playerOwner.InvalidateNetworkCache();
		}
		parent?.MarkDirty();
		onDirty?.Invoke();
	}

	public DroppedItemContainer Drop(string prefab, Vector3 pos, Quaternion rot, float destroyPercent)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		if (itemList == null || itemList.Count == 0)
		{
			return null;
		}
		BaseEntity baseEntity = GameManager.server.CreateEntity(prefab, pos, rot);
		if ((Object)(object)baseEntity == (Object)null)
		{
			return null;
		}
		DroppedItemContainer droppedItemContainer = baseEntity as DroppedItemContainer;
		if ((Object)(object)droppedItemContainer != (Object)null)
		{
			droppedItemContainer.TakeFrom(new ItemContainer[1] { this }, destroyPercent);
		}
		droppedItemContainer.Spawn();
		return droppedItemContainer;
	}

	public static DroppedItemContainer Drop(string prefab, Vector3 pos, Quaternion rot, params ItemContainer[] containers)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		foreach (ItemContainer itemContainer in containers)
		{
			num += ((itemContainer.itemList != null) ? itemContainer.itemList.Count : 0);
		}
		if (num == 0)
		{
			return null;
		}
		BaseEntity baseEntity = GameManager.server.CreateEntity(prefab, pos, rot);
		if ((Object)(object)baseEntity == (Object)null)
		{
			return null;
		}
		DroppedItemContainer droppedItemContainer = baseEntity as DroppedItemContainer;
		if ((Object)(object)droppedItemContainer != (Object)null)
		{
			droppedItemContainer.TakeFrom(containers, 0f);
		}
		droppedItemContainer.Spawn();
		return droppedItemContainer;
	}

	public BaseEntity GetEntityOwner(bool returnHeldEntity = false)
	{
		ItemContainer itemContainer = this;
		for (int i = 0; i < 10; i++)
		{
			if ((Object)(object)itemContainer.entityOwner != (Object)null)
			{
				return itemContainer.entityOwner;
			}
			if ((Object)(object)itemContainer.playerOwner != (Object)null)
			{
				return itemContainer.playerOwner;
			}
			if (returnHeldEntity)
			{
				BaseEntity baseEntity = itemContainer.parent?.GetHeldEntity();
				if ((Object)(object)baseEntity != (Object)null)
				{
					return baseEntity;
				}
			}
			ItemContainer itemContainer2 = itemContainer.parent?.parent;
			if (itemContainer2 == null || itemContainer2 == itemContainer)
			{
				return null;
			}
			itemContainer = itemContainer2;
		}
		return null;
	}

	public void OnChanged()
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			itemList[i].OnChanged();
		}
	}

	public Item FindItemByUID(ItemId iUID)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if (item.IsValid())
			{
				Item item2 = item.FindItem(iUID);
				if (item2 != null)
				{
					return item2;
				}
			}
		}
		return null;
	}

	public bool IsFull(bool checkForPartialStacks = false)
	{
		if (!checkForPartialStacks)
		{
			return itemList.Count >= capacity;
		}
		if (itemList.Count < capacity)
		{
			return false;
		}
		foreach (Item item in itemList)
		{
			if (item.IsValid() && item.amount < item.MaxStackable())
			{
				return false;
			}
		}
		return true;
	}

	public bool HasSpaceFor(Item item)
	{
		if (!IsFull())
		{
			return true;
		}
		return HasPartialStack(item);
	}

	public bool IsEmpty()
	{
		return itemList.Count == 0;
	}

	public bool HasPartialStack(Item toStack, out int slot)
	{
		slot = -1;
		foreach (Item item in itemList)
		{
			if (item.info.itemid == toStack.info.itemid && item.amount < item.MaxStackable() && toStack.CanStack(item))
			{
				slot = item.position;
				return true;
			}
		}
		return false;
	}

	public float GetRadioactiveMaterialInContainer()
	{
		float num = 0f;
		foreach (Item item in itemList)
		{
			num += item.radioactivity;
		}
		return num;
	}

	public bool HasPartialStack(Item toStack)
	{
		int slot;
		return HasPartialStack(toStack, out slot);
	}

	public bool CanAccept(Item item)
	{
		if (IsFull())
		{
			return false;
		}
		return true;
	}

	public int GetMaxTransferAmount(ItemDefinition def)
	{
		int num = ContainerMaxStackSize();
		foreach (Item item in itemList)
		{
			if ((Object)(object)item.info == (Object)(object)def)
			{
				num -= item.amount;
				if (num <= 0)
				{
					return 0;
				}
			}
		}
		return num;
	}

	public void SetOnlyAllowedItem(ItemDefinition def)
	{
		SetOnlyAllowedItems(def);
	}

	public void SetOnlyAllowedItems(ItemDefinition[] baseItems, params ItemDefinition[] additionalItems)
	{
		onlyAllowedItems = (from item in baseItems.Concat(additionalItems)
			where (Object)(object)item != (Object)null
			select item).ToArray();
	}

	public void SetOnlyAllowedItems(params ItemDefinition[] defs)
	{
		int num = 0;
		ItemDefinition[] array = defs;
		for (int i = 0; i < array.Length; i++)
		{
			if ((Object)(object)array[i] != (Object)null)
			{
				num++;
			}
		}
		onlyAllowedItems = new ItemDefinition[num];
		int num2 = 0;
		array = defs;
		foreach (ItemDefinition itemDefinition in array)
		{
			if ((Object)(object)itemDefinition != (Object)null)
			{
				onlyAllowedItems[num2] = itemDefinition;
				num2++;
			}
		}
	}

	public void SetBlacklist(ItemDefinition[] defs)
	{
		if (defs != null && defs.Length != 0)
		{
			blockedItems = new HashSet<ItemDefinition>(defs);
		}
	}

	internal bool Insert(Item item, BasePlayer sourcePlayer = null)
	{
		if (itemList.Contains(item))
		{
			return false;
		}
		if (IsFull())
		{
			return false;
		}
		if (!FindPosition(item))
		{
			return false;
		}
		itemList.Add(item);
		item.parent = this;
		MarkDirty();
		if (onItemAddedRemoved != null)
		{
			onItemAddedRemoved(item, arg2: true, sourcePlayer);
		}
		if (item.HasOnCycle)
		{
			if (itemsWithOnCycle == null)
			{
				itemsWithOnCycle = Pool.Get<ListHashSet<Item>>();
			}
			itemsWithOnCycle.Add(item);
		}
		ItemContainer itemContainer = parent?.parent;
		if (itemContainer != null && itemContainer.onItemContentsChanged != null)
		{
			itemContainer.onItemContentsChanged(item, this, arg3: true, sourcePlayer);
		}
		Interface.CallHook("OnItemAddedToContainer", this, item, sourcePlayer);
		return true;
	}

	public bool SlotTaken(Item item, int i)
	{
		if (IsSlotReserved(item, i))
		{
			return true;
		}
		return GetSlot(i) != null;
	}

	public bool IsSlotReserved(Item item, int slot)
	{
		if (slotIsReserved != null)
		{
			return slotIsReserved(item, slot);
		}
		return false;
	}

	public Item GetSlot(int slot)
	{
		if (slot == -1)
		{
			return null;
		}
		_ = itemList.Count;
		foreach (Item item in itemList)
		{
			if (item.position == slot)
			{
				return item;
			}
		}
		return null;
	}

	public bool TryGetItemAtSlot(int slot, out Item item)
	{
		item = GetSlot(slot);
		return item != null;
	}

	public bool QuickIndustrialPreCheck(Item toTransfer, Vector2i range, int fakeSlots, out int foundSlot)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_012d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		int num = range.y - range.x + 1;
		Span<bool> span = stackalloc bool[num];
		int count = itemList.Count;
		int num2 = 0;
		foundSlot = -1;
		for (int i = 0; i < count; i++)
		{
			Item item = itemList[i];
			int position = item.position;
			if (position < range.x || position > range.y)
			{
				continue;
			}
			num2++;
			span[position - range.x] = true;
			if (item.amount >= item.info.stackable || item.IsRemoved())
			{
				continue;
			}
			if (toTransfer.IsBlueprint())
			{
				if (item.blueprintTarget != toTransfer.blueprintTarget)
				{
					continue;
				}
			}
			else if ((Object)(object)item.info != (Object)(object)toTransfer.info)
			{
				continue;
			}
			if (item.instanceData == null || item.CanStack(toTransfer))
			{
				foundSlot = position;
				return true;
			}
		}
		if (num2 + fakeSlots >= num)
		{
			return false;
		}
		for (int j = range.x; j <= range.y; j++)
		{
			if (!span[j - range.x] && CanAcceptItem(null, toTransfer, j) == CanAcceptResult.CanAccept)
			{
				return true;
			}
		}
		return false;
	}

	public bool FindPosition(Item item)
	{
		int position = item.position;
		item.position = -1;
		if (position >= 0 && !SlotTaken(item, position))
		{
			item.position = position;
			return true;
		}
		for (int i = 0; i < capacity; i++)
		{
			if (!SlotTaken(item, i))
			{
				item.position = i;
				return true;
			}
		}
		return false;
	}

	public bool HasItem(ItemDefinition searchFor)
	{
		if ((Object)(object)searchFor == (Object)null)
		{
			return false;
		}
		foreach (Item item in itemList)
		{
			if (item != null && (Object)(object)item.info == (Object)(object)searchFor)
			{
				return true;
			}
		}
		return false;
	}

	public void SetLocked(bool isLocked, bool lockSubItems = false)
	{
		SetFlag(Flag.IsLocked, isLocked);
		if (lockSubItems)
		{
			SetSubItemsLocked(isLocked);
		}
		MarkDirty();
	}

	private void SetSubItemsLocked(bool isLocked)
	{
		if (itemList == null)
		{
			return;
		}
		foreach (Item item in itemList)
		{
			if (item != null && item.contents != null)
			{
				item.contents.SetLocked(isLocked);
			}
		}
	}

	internal bool Remove(Item item, BasePlayer sourcePlayer = null)
	{
		if (!itemList.Contains(item))
		{
			return false;
		}
		onPreItemRemove?.Invoke(item, sourcePlayer);
		itemList.Remove(item);
		item.parent = null;
		onItemParentChanged?.Invoke(parent, item);
		onItemAddedRemoved?.Invoke(item, arg2: false, sourcePlayer);
		if (item.HasOnCycle)
		{
			itemsWithOnCycle.Remove(item);
			if (CollectionEx.IsEmpty((ICollection<Item>)itemsWithOnCycle))
			{
				Pool.FreeUnmanaged<Item>(ref itemsWithOnCycle);
			}
		}
		ItemContainer itemContainer = parent?.parent;
		if (itemContainer != null && itemContainer.onItemContentsChanged != null)
		{
			itemContainer.onItemContentsChanged(item, this, arg3: false, sourcePlayer);
		}
		MarkDirty();
		Interface.CallHook("OnItemRemovedFromContainer", this, item, sourcePlayer);
		return true;
	}

	public void UseAmount(ItemDefinition def, ref int amount)
	{
		int num = itemList.Count - 1;
		while (num >= 0 && amount > 0)
		{
			Item item = itemList[num];
			if (item != null && item.amount > 0 && item.info.itemid == def.itemid)
			{
				int num2 = Mathf.Min(amount, item.amount);
				item.UseItem(num2);
				amount -= num2;
			}
			num--;
		}
	}

	public void Clear()
	{
		if (itemList.Count == 0)
		{
			return;
		}
		foreach (Item item in itemList)
		{
			onPreItemRemove?.Invoke(item, null);
			item.parent = null;
			item.Remove();
			onItemAddedRemoved?.Invoke(item, arg2: false, null);
			ItemContainer itemContainer = parent?.parent;
			if (itemContainer != null && itemContainer.onItemContentsChanged != null)
			{
				itemContainer.onItemContentsChanged(item, this, arg3: false, null);
			}
		}
		itemList.Clear();
		if (itemsWithOnCycle != null)
		{
			itemsWithOnCycle.Clear();
			Pool.FreeUnmanaged<Item>(ref itemsWithOnCycle);
		}
		MarkDirty();
	}

	public void Kill()
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		parent = null;
		onDirty = null;
		canAcceptItem = null;
		slotIsReserved = null;
		onItemAddedRemoved = null;
		onItemContentsChanged = null;
		onPreItemRemove = null;
		if (uid.IsValid && Net.sv != null)
		{
			Net.sv.ReturnUID(uid.Value);
			uid = default;
		}
		Clear();
	}

	public int GetAmount(int itemid, bool onlyUsableAmounts = false, bool redirectAllowed = false)
	{
		int num = 0;
		foreach (Item item in itemList)
		{
			if (item.info.MatchesItemId(itemid, redirectAllowed))
			{
				num += item.amount;
			}
		}
		return num;
	}

	public int GetAmount(int blueprintBaseId, int itemId, bool onlyUsableAmounts = false)
	{
		int num = 0;
		foreach (Item item in itemList)
		{
			if (item.info.itemid == blueprintBaseId && item.blueprintTarget == itemId)
			{
				num += item.amount;
			}
		}
		return num;
	}

	public int GetOkConditionAmount(int itemid, bool onlyUsableAmounts = false, bool redirectAllowed = false)
	{
		int num = 0;
		foreach (Item item in itemList)
		{
			if (item.info.MatchesItemId(itemid, redirectAllowed) && !(item.condition <= 0f))
			{
				num += item.amount;
			}
		}
		return num;
	}

	public Item FindItemByItemID(int itemid)
	{
		return FindItemByItemID(itemid, partialStackOnly: false);
	}

	public Item FindItemByItemID(int itemid, bool partialStackOnly)
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if (item.info.itemid == itemid && (!partialStackOnly || item.amount < item.MaxStackable()))
			{
				return item;
			}
		}
		return null;
	}

	public Item FindItemByItemName(string name)
	{
		ItemDefinition itemDefinition = ItemManager.FindItemDefinition(name);
		if ((Object)(object)itemDefinition == (Object)null)
		{
			return null;
		}
		for (int i = 0; i < itemList.Count; i++)
		{
			if ((Object)(object)itemList[i].info == (Object)(object)itemDefinition)
			{
				return itemList[i];
			}
		}
		return null;
	}

	public Item FindBySubEntityID(NetworkableId subEntityID)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		if (!subEntityID.IsValid)
		{
			return null;
		}
		foreach (Item item in itemList)
		{
			if (item.instanceData != null && item.instanceData.subEntity == subEntityID)
			{
				return item;
			}
		}
		return null;
	}

	[PoolAnalyzerNonCaching]
	public void FindItemsByItemID(List<Item> list, int itemid)
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if (item.info.itemid == itemid)
			{
				list.Add(item);
			}
		}
	}

	[PoolAnalyzerNonCaching]
	public void FindItemsByItemID(int itemId, BufferList<Item> found)
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if (item.info.itemid == itemId)
			{
				found.Add(item);
			}
		}
	}

	[PoolAnalyzerGetWrapper]
	public ItemContainer Save(bool bIncludeContainer = true, bool stripBelt = false)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		bool flag = stripBelt && ConVar.AntiHack.hotbar_network_mode == 1;
		ItemId val = ((flag && (Object)(object)playerOwner != (Object)null) ? playerOwner.svActiveItemID : default(ItemId));
		ItemContainer val2 = Pool.Get<ItemContainer>();
		val2.contents = Pool.Get<List<Item>>();
		val2.UID = uid;
		val2.slots = capacity;
		val2.temperature = temperature;
		val2.allowedContents = (int)allowedContents;
		if (HasLimitedAllowedItems)
		{
			val2.allowedItems = Pool.Get<List<int>>();
			for (int i = 0; i < onlyAllowedItems.Length; i++)
			{
				if ((Object)(object)onlyAllowedItems[i] != (Object)null)
				{
					val2.allowedItems.Add(onlyAllowedItems[i].itemid);
				}
			}
		}
		val2.flags = (int)flags;
		val2.maxStackSize = maxStackSize;
		val2.allowItemsToIncreaseToMaxStackSize = allowItemsToIncreaseToMaxStackSize;
		val2.volume = containerVolume;
		if (availableSlots != null && availableSlots.Count > 0)
		{
			val2.availableSlots = Pool.Get<List<int>>();
			for (int j = 0; j < availableSlots.Count; j++)
			{
				val2.availableSlots.Add((int)availableSlots[j]);
			}
		}
		for (int k = 0; k < itemList.Count; k++)
		{
			Item item = itemList[k];
			if (item.IsValid() && (!flag || (!(item.uid != val) && item.GetHeldEntity() is HeldEntity)))
			{
				val2.contents.Add(item.Save(bIncludeContainer));
			}
		}
		return val2;
	}

	public void Load(ItemContainer container)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("ItemContainer.Load"))
		{
			uid = container.UID;
			capacity = container.slots;
			temperature = container.temperature;
			flags = (Flag)container.flags;
			allowedContents = ((container.allowedContents == 0) ? ContentsType.Generic : ((ContentsType)container.allowedContents));
			if (container.allowedItems != null && container.allowedItems.Count > 0)
			{
				onlyAllowedItems = new ItemDefinition[container.allowedItems.Count];
				for (int i = 0; i < container.allowedItems.Count; i++)
				{
					onlyAllowedItems[i] = ItemManager.FindItemDefinition(container.allowedItems[i]);
				}
			}
			else
			{
				onlyAllowedItems = null;
			}
			maxStackSize = container.maxStackSize;
			allowItemsToIncreaseToMaxStackSize = container.allowItemsToIncreaseToMaxStackSize;
			containerVolume = container.volume;
			availableSlots.Clear();
			if (container.availableSlots != null)
			{
				for (int j = 0; j < container.availableSlots.Count; j++)
				{
					availableSlots.Add((ItemSlot)container.availableSlots[j]);
				}
			}
			List<Item> list = itemList;
			itemList = Pool.Get<List<Item>>();
			itemsWithOnCycle?.Clear();
			Func<Item, int, bool> func = slotIsReserved;
			slotIsReserved = null;
			using (TimeWarning.New("container.contents"))
			{
				foreach (Item content in container.contents)
				{
					Item created = null;
					foreach (Item item in list)
					{
						if (item.uid == content.UID)
						{
							created = item;
							break;
						}
					}
					created = ItemManager.Load(content, created, isServer);
					if (created != null)
					{
						created.parent = this;
						created.position = content.slot;
						Insert(created);
					}
				}
			}
			slotIsReserved = func;
			using (TimeWarning.New("Delete old items"))
			{
				foreach (Item item2 in list)
				{
					if (!itemList.Contains(item2))
					{
						item2.Remove();
					}
				}
			}
			Pool.Free<Item>(ref list, false);
			if (itemsWithOnCycle != null && CollectionEx.IsEmpty((ICollection<Item>)itemsWithOnCycle))
			{
				Pool.Free<Item>(ref itemsWithOnCycle, false);
			}
			dirty = true;
		}
	}

	public BasePlayer GetOwnerPlayer()
	{
		return playerOwner;
	}

	public int ContainerMaxStackSize()
	{
		if (maxStackSize <= 0)
		{
			return int.MaxValue;
		}
		return maxStackSize;
	}

	[PoolAnalyzerNonCaching]
	public int Take(List<Item> collect, int itemid, int iAmount, bool takeBroken = true, bool redirectAllowed = false)
	{
		int num = 0;
		if (iAmount == 0)
		{
			return num;
		}
		List<Item> list = Pool.Get<List<Item>>();
		List<Item> list2 = Pool.Get<List<Item>>();
		for (int i = 0; i < ((!redirectAllowed) ? 1 : 2); i++)
		{
			if (num >= iAmount)
			{
				break;
			}
			bool flag = i == 1;
			foreach (Item item2 in itemList)
			{
				if (!item2.IsValid() || !item2.info.MatchesItemId(itemid, redirectAllowed) || item2.info.itemid != itemid != flag || (!takeBroken && item2.info.condition.enabled && item2.condition <= 0f))
				{
					continue;
				}
				int num2 = iAmount - num;
				if (num2 <= 0)
				{
					continue;
				}
				if (item2.amount > num2)
				{
					num += num2;
					if (collect != null)
					{
						Item item = item2.SplitItem(num2);
						if (item != null)
						{
							item.CollectedForCrafting(playerOwner);
							collect.Add(item);
						}
					}
					else
					{
						item2.UseItem(num2);
					}
					break;
				}
				if (item2.amount <= num2)
				{
					num += item2.amount;
					if (collect != null)
					{
						collect.Add(item2);
						list.Add(item2);
					}
					else
					{
						list2.Add(item2);
					}
				}
				if (num == iAmount)
				{
					break;
				}
			}
		}
		foreach (Item item3 in list)
		{
			item3.RemoveFromContainer();
		}
		foreach (Item item4 in list2)
		{
			item4.Remove();
		}
		Pool.Free<Item>(ref list, false);
		Pool.Free<Item>(ref list2, false);
		ItemManager.DoRemoves();
		return num;
	}

	public bool TryTakeOne(int itemid, out Item item)
	{
		item = null;
		foreach (Item item3 in itemList)
		{
			if (item3.info.itemid == itemid)
			{
				if (item3.amount > 1)
				{
					item3.MarkDirty();
					item3.amount--;
					Item item2 = ItemManager.CreateByItemID(itemid, 1, 0uL, 0uL);
					item2.amount = 1;
					item2.CollectedForCrafting(playerOwner);
					item = item2;
				}
				else
				{
					item = item3;
				}
				break;
			}
		}
		if (item != null)
		{
			item.RemoveFromContainer();
			return true;
		}
		return false;
	}

	public bool GiveItem(Item item, ItemContainer container = null, GiveItemOptions options = GiveItemOptions.None)
	{
		if (item == null)
		{
			return false;
		}
		if (container != null && item.MoveToContainer(container))
		{
			return true;
		}
		return item.MoveToContainer(this);
	}

	public void OnCycle(float delta)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		if (itemsWithOnCycle == null)
		{
			return;
		}
		using (TimeWarning.New("ItemContainer.OnCycle"))
		{
			Enumerator<Item> enumerator = itemsWithOnCycle.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Item current = enumerator.Current;
					if (current.IsValid())
					{
						current.OnCycle(delta);
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
	}

	public Item FindAmmo(AmmoTypes ammoType)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i].FindAmmo(ammoType);
			if (item != null)
			{
				return item;
			}
		}
		return null;
	}

	[PoolAnalyzerNonCaching]
	public void FindAmmo(List<Item> list, AmmoTypes ammoType)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < itemList.Count; i++)
		{
			itemList[i].FindAmmo(list, ammoType);
		}
	}

	public bool HasAmmo(AmmoTypes ammoType)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < itemList.Count; i++)
		{
			if (itemList[i].HasAmmo(ammoType))
			{
				return true;
			}
		}
		return false;
	}

	public int GetAmmoAmount(ItemDefinition specificAmmo)
	{
		int num = 0;
		for (int i = 0; i < itemList.Count; i++)
		{
			num += (((Object)(object)itemList[i].info == (Object)(object)specificAmmo) ? itemList[i].amount : 0);
		}
		return num;
	}

	public int GetAmmoAmount(AmmoTypes ammoType)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		for (int i = 0; i < itemList.Count; i++)
		{
			num += itemList[i].GetAmmoAmount(ammoType);
		}
		return num;
	}

	public int TotalItemAmount()
	{
		int num = 0;
		for (int i = 0; i < itemList.Count; i++)
		{
			num += itemList[i].amount;
		}
		return num;
	}

	public bool HasAny(ItemDefinition itemDef)
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if ((Object)(object)item.info == (Object)(object)itemDef && item.amount > 0)
			{
				return true;
			}
		}
		return false;
	}

	public bool HasAnyWithSpace(ItemDefinition itemDef)
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if ((Object)(object)item.info == (Object)(object)itemDef && item.amount > 0 && item.amount < item.info.stackable)
			{
				return true;
			}
		}
		return false;
	}

	public int GetTotalItemAmount(Item item, int slotStartInclusive, int slotEndInclusive)
	{
		int num = 0;
		foreach (Item item2 in itemList)
		{
			if (item2.position < slotStartInclusive || item2.position > slotEndInclusive)
			{
				continue;
			}
			if (item.IsBlueprint())
			{
				if (item2.IsBlueprint() && item2.blueprintTarget == item.blueprintTarget)
				{
					num += item2.amount;
				}
			}
			else if ((Object)(object)item2.info == (Object)(object)item.info || (Object)(object)item2.info.isRedirectOf == (Object)(object)item.info || (Object)(object)item.info.isRedirectOf == (Object)(object)item2.info)
			{
				num += item2.amount;
			}
			else if ((Object)(object)item2.info.isRedirectOf != (Object)null && (Object)(object)item2.info.isRedirectOf == (Object)(object)item.info.isRedirectOf)
			{
				num += item2.amount;
			}
		}
		return num;
	}

	public int TotalItemAmount(ItemDefinition itemDef)
	{
		int num = 0;
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if ((Object)(object)item.info == (Object)(object)itemDef)
			{
				num += item.amount;
			}
		}
		return num;
	}

	public int GetTotalCategoryAmount(ItemCategory category, int slotStartInclusive, int slotEndInclusive)
	{
		int num = 0;
		for (int i = slotStartInclusive; i <= slotEndInclusive; i++)
		{
			Item slot = GetSlot(i);
			if (slot != null && slot.info.category == category)
			{
				num += slot.amount;
			}
		}
		return num;
	}

	public void AddItem(ItemDefinition itemToCreate, int amount, ulong skin = 0uL, LimitStack limitStack = LimitStack.Existing)
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			if (amount == 0)
			{
				return;
			}
			Item item = itemList[i];
			if ((Object)(object)item.info != (Object)(object)itemToCreate)
			{
				continue;
			}
			int num = item.MaxStackable();
			if (num > item.amount || limitStack == LimitStack.None)
			{
				if (limitStack == LimitStack.None)
				{
					item.amount += amount;
					amount -= amount;
					onItemAddedToStack?.Invoke(item, amount, null);
				}
				else
				{
					int num2 = Mathf.Min(num - item.amount, amount);
					item.amount += num2;
					amount -= num2;
					onItemAddedToStack?.Invoke(item, num2, null);
				}
				MarkDirty();
			}
		}
		if (amount == 0)
		{
			return;
		}
		int num3;
		if (limitStack != LimitStack.All)
		{
			num3 = int.MaxValue;
		}
		else
		{
			num3 = ((!allowItemsToIncreaseToMaxStackSize) ? Mathf.Min(itemToCreate.stackable, ContainerMaxStackSize()) : Mathf.Max(itemToCreate.stackable, ContainerMaxStackSize()));
		}
		if (num3 <= 0)
		{
			return;
		}
		while (amount > 0)
		{
			int num4 = Mathf.Min(amount, num3);
			Item item2 = ItemManager.Create(itemToCreate, num4, skin, isServerSide: true, 0uL);
			amount -= num4;
			if (!item2.MoveToContainer(this))
			{
				item2.Remove();
			}
		}
	}

	public bool TryMoveAllItems(ItemContainer target)
	{
		for (int num = itemList.Count - 1; num >= 0; num--)
		{
			if (!itemList[num].MoveToContainer(target))
			{
				return false;
			}
		}
		return true;
	}

	public void MoveAllItems(ItemContainer target, BasePlayer notifyTarget = null)
	{
		for (int num = itemList.Count - 1; num >= 0; num--)
		{
			Item item = itemList[num];
			int amount = item.amount;
			if (item.MoveToContainer(target) && (Object)(object)notifyTarget != (Object)null)
			{
				notifyTarget.Command("note.inv", item.info.itemid, amount);
			}
		}
	}

	[PoolAnalyzerNonCaching]
	public void RemoveFractionOfContainer(List<Item> removedItems, float removeFraction)
	{
		removeFraction = Mathf.Clamp01(removeFraction);
		if (itemList.Count == 0 || removeFraction == 0f)
		{
			return;
		}
		List<Item> list = Pool.Get<List<Item>>();
		Dictionary<ItemDefinition, float> dictionary = Pool.Get<Dictionary<ItemDefinition, float>>();
		for (int num = itemList.Count - 1; num >= 0; num--)
		{
			Item item = itemList[num];
			if (item.amount == 1)
			{
				list.Add(item);
			}
			else
			{
				float num2 = (float)item.amount * removeFraction;
				int num3 = Mathf.FloorToInt(num2);
				float num4 = num2 - (float)num3;
				if (num4 > 0f)
				{
					if (!dictionary.TryGetValue(item.info, out var value))
					{
						float num5 = num4;
						if (Random.Range(0f, 1f) < num5)
						{
							num4 = -1f + num5;
							num3++;
						}
						else
						{
							num4 += removeFraction;
						}
						dictionary.Add(item.info, num4);
					}
					else
					{
						num4 += value;
						if (num4 > 1f)
						{
							num3++;
							num4--;
						}
						dictionary[item.info] = num4;
					}
				}
				if (num3 > 0)
				{
					if (num3 == item.amount)
					{
						removedItems.Add(item);
						item.RemoveFromContainer();
					}
					else
					{
						removedItems.Add(item.SplitItem(num3));
					}
				}
			}
		}
		int num6 = Mathf.RoundToInt((float)list.Count * removeFraction);
		ListEx.Shuffle<Item>(list, (uint)Random.Range(0, 1000000000));
		for (int i = 0; i < num6; i++)
		{
			Item item2 = list[i];
			removedItems.Add(item2);
			item2.RemoveFromContainer();
		}
		Pool.FreeUnmanaged<Item>(ref list);
		Pool.FreeUnmanaged<ItemDefinition, float>(ref dictionary);
	}

	[PoolAnalyzerNonCaching]
	public void RemoveItemsFromContainer(List<Item> removedItems, ItemDefinition[] targetItems)
	{
		for (int num = itemList.Count - 1; num >= 0; num--)
		{
			Item item = itemList[num];
			foreach (ItemDefinition itemDefinition in targetItems)
			{
				if (!((Object)(object)itemDefinition == (Object)null) && ((Object)(object)item.info == (Object)(object)itemDefinition || (Object)(object)item.info.isRedirectOf == (Object)(object)itemDefinition))
				{
					item.RemoveFromContainer();
					removedItems.Add(item);
					break;
				}
			}
		}
	}

	public void MergeAllStacks()
	{
		List<Item> list = Pool.Get<List<Item>>();
		list.AddRange(itemList);
		foreach (Item item in list)
		{
			item.RemoveFromContainer();
		}
		foreach (Item item2 in list)
		{
			item2.MoveToContainer(this);
		}
		Pool.Free<Item>(ref list, false);
	}

	public void OnMovedToWorld()
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			itemList[i].OnMovedToWorld();
		}
	}

	public void OnRemovedFromWorld()
	{
		for (int i = 0; i < itemList.Count; i++)
		{
			itemList[i].OnRemovedFromWorld();
		}
	}

	public uint ContentsDeepHash(bool ignoreBackContents = false)
	{
		uint num = 0u;
		for (int i = 0; i < capacity; i++)
		{
			Item slot = GetSlot(i);
			if (slot == null)
			{
				continue;
			}
			num = CRC.Compute32(num, slot.info.itemid);
			num = CRC.Compute32(num, slot.skin);
			num = CRC.Compute32(num, slot.uid.Value);
			if ((slot.IsBackpack() && ignoreBackContents) || slot.contents == null)
			{
				continue;
			}
			for (int j = 0; j < slot.contents.capacity; j++)
			{
				Item slot2 = slot.contents.GetSlot(j);
				if (slot2 != null)
				{
					num = CRC.Compute32(num, slot2.info.itemid);
				}
			}
		}
		return num;
	}

	public ItemContainer FindContainer(ItemContainerId id)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		if (id == uid)
		{
			return this;
		}
		for (int i = 0; i < itemList.Count; i++)
		{
			Item item = itemList[i];
			if (item.contents != null)
			{
				ItemContainer itemContainer = item.contents.FindContainer(id);
				if (itemContainer != null)
				{
					return itemContainer;
				}
			}
		}
		return null;
	}

	public CanAcceptResult CanAcceptItem(BasePlayer player, Item item, int targetPos)
	{
		if (canAcceptItem != null && !canAcceptItem(player, item, targetPos))
		{
			return CanAcceptResult.CannotAccept;
		}
		if (isServer && availableSlots != null && availableSlots.Count > 0)
		{
			if (item.info.occupySlots == 0 || item.info.occupySlots == ItemSlot.None)
			{
				return CanAcceptResult.CannotAccept;
			}
			if (item.isBroken)
			{
				return CanAcceptResult.CannotAccept;
			}
			int num = 0;
			foreach (ItemSlot availableSlot in availableSlots)
			{
				num |= (int)availableSlot;
			}
			if (((uint)num & (uint)item.info.occupySlots) != (uint)item.info.occupySlots)
			{
				return CanAcceptResult.CannotAcceptRightNow;
			}
		}
		if ((allowedContents & item.info.itemType) != item.info.itemType)
		{
			return CanAcceptResult.CannotAccept;
		}
		if (HasLimitedAllowedItems)
		{
			bool flag = false;
			for (int i = 0; i < onlyAllowedItems.Length; i++)
			{
				if ((Object)(object)onlyAllowedItems[i] == (Object)(object)item.info)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return CanAcceptResult.CannotAccept;
			}
		}
		object obj = Interface.CallHook("CanAcceptItem", this, item, targetPos, player);
		if (obj is CanAcceptResult)
		{
			return (CanAcceptResult)obj;
		}
		if (blockedItems != null && blockedItems.Contains(item.info))
		{
			return CanAcceptResult.CannotAccept;
		}
		if (item.GetItemVolume() > containerVolume)
		{
			return CanAcceptResult.CannotAccept;
		}
		return CanAcceptResult.CanAccept;
	}

	public bool HasBackpackItem()
	{
		foreach (Item item in itemList)
		{
			if (!item.isBroken && item.IsBackpack())
			{
				return true;
			}
		}
		return false;
	}

	public void BubbleUpRadiationChanged(Item item, float amount)
	{
		if (parent != null && parent.parent != null)
		{
			parent?.parent?.onItemRadiationChanged?.Invoke(parent, 0f);
		}
	}
}
