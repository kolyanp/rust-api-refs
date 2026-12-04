using System;
using System.Collections.Generic;
using Rust.UI.MainMenu;
using UnityEngine;

public class FakeSteamItemStub : IPlayerItemDefinition, IEquatable<IPlayerItemDefinition>
{
	private readonly SteamInventoryAsset _steamItemSource;

	private readonly IPlayerItemDefinition _itemSource;

	public readonly ItemStoreTakeover TakeoverSource;

	private string tags;

	public IPlayerItemDefinition Source => _itemSource;

	public int DefinitionId => _steamItemSource.id;

	public string Name
	{
		get
		{
			if (!TakeoverSource.IsValid())
			{
				return _steamItemSource.displayName.translated;
			}
			return TakeoverSource.NameOverride.english;
		}
	}

	public string Description => string.Empty;

	public string Type
	{
		get
		{
			IPlayerItemDefinition itemSource = _itemSource;
			if (itemSource == null)
			{
				return null;
			}
			return itemSource.Type;
		}
	}

	public string IconUrl => string.Empty;

	public Sprite Icon
	{
		get
		{
			if (!((Object)(object)_steamItemSource != (Object)null))
			{
				return null;
			}
			return _steamItemSource.icon;
		}
	}

	public int LocalPrice => 0;

	public string LocalPriceFormatted
	{
		get
		{
			IPlayerItemDefinition itemSource = _itemSource;
			if (itemSource == null)
			{
				return null;
			}
			return itemSource.LocalPriceFormatted;
		}
	}

	public string PriceCategory
	{
		get
		{
			IPlayerItemDefinition itemSource = _itemSource;
			if (itemSource == null)
			{
				return null;
			}
			return itemSource.PriceCategory;
		}
	}

	public bool IsGenerator => false;

	public bool IsTradable => false;

	public bool IsMarketable => false;

	public string StoreTags => tags;

	public DateTime Created { get; }

	public DateTime Modified { get; }

	public string ItemShortName => (_steamItemSource as SteamInventoryItem)?.itemname;

	public ulong WorkshopId
	{
		get
		{
			if (!(_steamItemSource is ItemSkin itemSkin))
			{
				return 0uL;
			}
			return itemSkin.workshopID;
		}
	}

	public ulong WorkshopDownload { get; }

	public string BundleContents
	{
		get
		{
			IPlayerItemDefinition itemSource = _itemSource;
			if (itemSource == null)
			{
				return null;
			}
			return itemSource.BundleContents;
		}
	}

	public string StoreImages
	{
		get
		{
			IPlayerItemDefinition itemSource = _itemSource;
			if (itemSource == null)
			{
				return null;
			}
			return itemSource.StoreImages;
		}
	}

	public string StoreSubtitle
	{
		get
		{
			IPlayerItemDefinition itemSource = _itemSource;
			if (itemSource == null)
			{
				return null;
			}
			return itemSource.StoreSubtitle;
		}
	}

	public FakeSteamItemStub(ItemStoreTakeover backing, IPlayerItemDefinition itemDef)
	{
		if ((Object)(object)backing.Item != (Object)null)
		{
			TakeoverSource = backing;
			_steamItemSource = backing.Item;
			_itemSource = itemDef;
		}
	}

	public FakeSteamItemStub(SteamInventoryAsset steamInventoryAssetSource, string tags = null)
	{
		_steamItemSource = steamInventoryAssetSource;
		this.tags = tags;
	}

	public FakeSteamItemStub(SteamDLCItem dlcItemBacking)
	{
		SteamInventoryItem steamInventoryItem = ScriptableObject.CreateInstance<SteamInventoryItem>();
		steamInventoryItem.id = dlcItemBacking.dlcAppID;
		steamInventoryItem.displayName = dlcItemBacking.dlcName;
		tags = "DLC";
		_steamItemSource = steamInventoryItem;
	}

	public bool Equals(IPlayerItemDefinition other)
	{
		return other.DefinitionId == DefinitionId;
	}

	public IEnumerable<PlayerItemRecipe> GetRecipesContainingThis()
	{
		return null;
	}
}
