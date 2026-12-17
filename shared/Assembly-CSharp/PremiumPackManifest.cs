using System;
using System.Collections.Generic;
using Facepunch;
using Facepunch.Models;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Premium Pack Manifest")]
public class PremiumPackManifest : ScriptableObject
{
	[Serializable]
	public struct Perk
	{
		public Sprite Icon;

		public Sprite Logo;

		public Phrase Title;

		public Phrase Subtitle;

		public Phrase Description;

		public bool ShowSubtitleInSubscribeRow;
	}

	public const string AssetPath = "Assets/Content/premium/PremiumPackManifest.asset";

	public const int RefundWindowDays = 14;

	public static PremiumPackManifest Instance;

	public List<Perk> Perks = new List<Perk>();

	public static PremiumPackManifest Get()
	{
		if ((Object)(object)Instance == (Object)null)
		{
			Instance = FileSystem.Load<PremiumPackManifest>("Assets/Content/premium/PremiumPackManifest.asset".ToLowerInvariant(), true);
		}
		return Instance;
	}

	public static ItemInfo[] GetMonthItems()
	{
		return Application.Manifest?.PremiumPass?.Items ?? Array.Empty<ItemInfo>();
	}

	public static ItemInfo[] GetNextMonthItems(UpcomingCycleInfo nextMonth)
	{
		return nextMonth?.Items ?? Array.Empty<ItemInfo>();
	}

	public static SteamInventoryAsset FindMonthItemAsset(int itemId)
	{
		SteamInventoryAsset steamInventoryAsset = ItemSkinDirectory.FindByInventoryDefinitionId(itemId).invItem;
		if ((Object)(object)steamInventoryAsset == (Object)null && SteamInventoryBundleDirectory.TryGet(itemId, out var bundle))
		{
			steamInventoryAsset = bundle.asset;
		}
		return steamInventoryAsset;
	}

	public static bool IsTradeLocked(int itemId)
	{
		if (!IsMarketableOnceUnlocked(itemId))
		{
			return false;
		}
		ItemInfo[] monthItems = GetMonthItems();
		foreach (ItemInfo val in monthItems)
		{
			if (val.ItemDefinitionId == itemId)
			{
				return true;
			}
			if (SteamInventoryBundleDirectory.TryGet(val.ItemDefinitionId, out var bundle) && bundle.contents != null && Array.IndexOf(bundle.contents, itemId) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private static bool IsMarketableOnceUnlocked(int itemId)
	{
		if (SteamInventoryBundleDirectory.TryGet(itemId, out var bundle) && bundle.contents != null)
		{
			int[] contents = bundle.contents;
			for (int i = 0; i < contents.Length; i++)
			{
				if (!IsMarketableOnceUnlocked(contents[i]))
				{
					return false;
				}
			}
			return true;
		}
		SteamInventoryItem invItem = ItemSkinDirectory.FindByInventoryDefinitionId(itemId).invItem;
		if (!((Object)(object)invItem == (Object)null) && !((Object)(object)invItem.steamCategory == (Object)null))
		{
			return invItem.steamCategory.canBeSoldToOtherUsers;
		}
		return true;
	}
}
