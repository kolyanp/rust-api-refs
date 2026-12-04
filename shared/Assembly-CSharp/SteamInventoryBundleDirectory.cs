using System;
using System.Collections.Generic;
using UnityEngine;

public class SteamInventoryBundleDirectory : ScriptableObject
{
	[Serializable]
	public struct Bundle
	{
		public int id;

		public string name;

		public int[] contents;

		private SteamInventoryBundle _asset;

		public SteamInventoryBundle asset
		{
			get
			{
				if ((Object)(object)_asset == (Object)null && !string.IsNullOrEmpty(name))
				{
					_asset = FileSystem.Load<SteamInventoryBundle>(name, true);
				}
				return _asset;
			}
		}
	}

	private static SteamInventoryBundleDirectory _Instance;

	public Bundle[] bundles;

	private static readonly Dictionary<int, int[]> SchemaBundles = new Dictionary<int, int[]>();

	public static SteamInventoryBundleDirectory Instance
	{
		get
		{
			if ((Object)(object)_Instance == (Object)null)
			{
				_Instance = FileSystem.Load<SteamInventoryBundleDirectory>("assets/steamskinbundles.asset", false);
			}
			return _Instance;
		}
	}

	public static bool TryGet(int definitionId, out Bundle bundle)
	{
		bundle = default;
		SteamInventoryBundleDirectory instance = Instance;
		if ((Object)(object)instance != (Object)null && instance.bundles != null)
		{
			Bundle[] array = instance.bundles;
			for (int i = 0; i < array.Length; i++)
			{
				Bundle bundle2 = array[i];
				if (bundle2.id == definitionId)
				{
					bundle = bundle2;
					return true;
				}
			}
		}
		return TryGetFromSchema(definitionId, out bundle);
	}

	private static bool TryGetFromSchema(int definitionId, out Bundle bundle)
	{
		bundle = default;
		if (!SchemaBundles.TryGetValue(definitionId, out var value))
		{
			IPlatformService instance = PlatformService.Instance;
			IPlayerItemDefinition val = ((instance != null) ? instance.GetItemDefinition(definitionId) : null);
			if (val == null)
			{
				return false;
			}
			value = ((val.Type == "bundle") ? ParseBundleContents(val.BundleContents) : null);
			SchemaBundles[definitionId] = value;
		}
		if (value == null)
		{
			return false;
		}
		bundle = new Bundle
		{
			id = definitionId,
			contents = value
		};
		return true;
	}

	private static int[] ParseBundleContents(string recipe)
	{
		if (string.IsNullOrEmpty(recipe))
		{
			return null;
		}
		List<int> list = new List<int>();
		string[] array = recipe.Split(';');
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('x');
			if (int.TryParse(array2[0], out var result))
			{
				int num = ((array2.Length <= 1 || !int.TryParse(array2[1], out var result2)) ? 1 : Mathf.Max(1, result2));
				for (int j = 0; j < num; j++)
				{
					list.Add(result);
				}
			}
		}
		if (list.Count <= 0)
		{
			return null;
		}
		return list.ToArray();
	}
}
