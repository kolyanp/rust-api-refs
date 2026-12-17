using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Entity Colour Swap Lookup")]
public class EntityColorSwapLookup : BaseScriptableObject
{
	[Serializable]
	public class ColorDataset
	{
		public string identifier;

		[InspectorName("Client ConVar")]
		public string clientConVar;

		public ColorDataEntry[] colorDataEntries = Array.Empty<ColorDataEntry>();

		public int count => colorDataEntries.Length;

		public bool IsValidId(uint colorId)
		{
			if (colorId >= 1)
			{
				return colorId <= count;
			}
			return false;
		}

		public bool TryGetEntry(uint colorId, out ColorDataEntry entry)
		{
			entry = (IsValidId(colorId) ? colorDataEntries[colorId - 1] : null);
			return entry != null;
		}

		public uint GetShownColorId(uint colorId)
		{
			return (uint)Mathf.Clamp((int)colorId, 1, count);
		}

		public uint GetPlayerPreference(BasePlayer player)
		{
			if ((Object)(object)player == (Object)null || string.IsNullOrEmpty(clientConVar))
			{
				return 0u;
			}
			int infoInt = player.GetInfoInt(clientConVar, 0);
			if (infoInt <= 0 || !IsValidId((uint)infoInt))
			{
				return 0u;
			}
			return (uint)infoInt;
		}
	}

	[Serializable]
	public class ColorDataEntry
	{
		public Phrase colorNamePhrase;

		public Phrase colorDescriptionPhrase;

		public Color materialColor;

		public Color radialSelectMenuColor;
	}

	private static EntityColorSwapLookup _instance;

	[SerializeField]
	private ColorDataset[] colorDatasets = Array.Empty<ColorDataset>();

	private Dictionary<string, ColorDataset> _colorDatasetLookup;

	public static EntityColorSwapLookup instance
	{
		get
		{
			if (_instance == null)
			{
				_instance = FileSystem.Load<EntityColorSwapLookup>("assets/content/config/entitycolourswaplookup.asset", true);
			}
			if (_instance == null)
			{
				Debug.LogError((object)"Failed to load EntityColorSwapLookup");
			}
			return _instance;
		}
	}

	public IReadOnlyList<ColorDataset> datasets => colorDatasets;

	private Dictionary<string, ColorDataset> colorDatasetLookup
	{
		get
		{
			if (_colorDatasetLookup == null)
			{
				_colorDatasetLookup = new Dictionary<string, ColorDataset>();
				ColorDataset[] array = colorDatasets;
				foreach (ColorDataset colorDataset in array)
				{
					if (!_colorDatasetLookup.TryAdd(colorDataset.identifier, colorDataset))
					{
						Debug.LogError((object)("Double color dataset identifier: (" + colorDataset.identifier + ") in EntityColorSwapLookup"), (Object)(object)this);
					}
				}
			}
			return _colorDatasetLookup;
		}
	}

	public bool TryGetColorDataset(string identifier, out ColorDataset colorDataset)
	{
		colorDataset = null;
		if (!string.IsNullOrEmpty(identifier))
		{
			return colorDatasetLookup.TryGetValue(identifier, out colorDataset);
		}
		return false;
	}

	private void OnValidate()
	{
		_colorDatasetLookup = null;
	}
}
