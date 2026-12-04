using System;
using System.Collections.Generic;
using ConVar;
using Rust;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Character Creator Manifest")]
public class CharacterCreatorManifest : ScriptableObject
{
	[Serializable]
	public class Entry
	{
		[Tooltip("Stable id, doubles as the icon filename rendered by the shot tool")]
		public string Shortname;

		public Phrase DisplayName;

		public Texture2D Icon;

		[Tooltip("Hair only: icon shown while the feminine body type is selected. Falls back to Icon")]
		public Texture2D IconFemale;

		[Tooltip("Body types only: 0 = masculine, 1 = feminine")]
		public int Value;

		public Texture2D GetIcon(bool female)
		{
			if (!female || !((Object)(object)IconFemale != (Object)null))
			{
				return Icon;
			}
			return IconFemale;
		}
	}

	[Serializable]
	public class CosmeticEntry : Entry
	{
		[Tooltip("Stable id stored in slots and sent over the network. Never reuse one")]
		public uint Id;

		[Tooltip("Only equippable if the player owns this steam item")]
		public SteamInventoryItem SteamItem;

		[Tooltip("Only equippable if the player owns this DLC")]
		public SteamDLCItem SteamDLC;

		public bool AdminOnly;

		public bool ValidForPlayer(BasePlayer player)
		{
			if (AdminOnly && (!player.IsAdmin || !player.IsDeveloper))
			{
				return false;
			}
			bool num = (Object)(object)SteamItem == (Object)null || player.blueprints.steamInventory.HasItem(SteamItem.id);
			bool flag = (Object)(object)SteamDLC == (Object)null || SteamDLC.CanUse(player);
			return num & flag;
		}
	}

	[Serializable]
	public class HairColourEntry
	{
		[Tooltip("Matched against each hair style's dye material names, e.g. Blonde finds MidLengthStraight_Blonde")]
		public string Shortname;

		public Phrase DisplayName;

		[Tooltip("Swatch shown in the creator. Leave alpha at 0 to use Colour while overriding, or the dye material's own colour")]
		public Color Swatch;

		[Tooltip("On: Colour and DetailColour replace the matched dye material's on every style, flattening the per-style tuning between them")]
		public bool OverrideColours;

		[Tooltip("Hair base colour (_Color)")]
		public Color Colour;

		[Tooltip("Ends and highlights (_DetailColor)")]
		public Color DetailColour;

		public bool Matches(HairDye dye)
		{
			if (!string.IsNullOrEmpty(Shortname) && (Object)(object)dye?.sourceMaterial != (Object)null)
			{
				return ((Object)dye.sourceMaterial).name.IndexOf(Shortname, StringComparison.OrdinalIgnoreCase) >= 0;
			}
			return false;
		}
	}

	[Serializable]
	public class EyeColourEntry
	{
		[Tooltip("Matched against the colour names in each face's EyeColourCollection, e.g. Blue finds Player.EyeColours.Light's Blue")]
		public string Shortname;

		public Phrase DisplayName;

		public Color Swatch;

		public bool Matches(EyeColourCollection.EyeColour colour)
		{
			return string.Equals(colour.Name, Shortname, StringComparison.OrdinalIgnoreCase);
		}
	}

	public List<Entry> BodyTypes = new List<Entry>();

	[Header("Hair Colours")]
	[Tooltip("The colours the creator offers, in this order. A style only shows the ones its dye set has a material for. Empty offers every dye")]
	public List<HairColourEntry> HairColours = new List<HairColourEntry>();

	[Header("Eye Colours")]
	[Tooltip("The colours the creator offers, in this order. A face only shows the ones its eye colour collection has. Empty offers every colour")]
	public List<EyeColourEntry> EyeColours = new List<EyeColourEntry>();

	[Header("Cosmetics")]
	public List<CosmeticEntry> Cosmetics = new List<CosmeticEntry>();

	[Header("Allowed Changes")]
	[Tooltip("Off: everyone keeps the body type their SteamID derives")]
	public bool AllowBodyTypeChange;

	[Tooltip("Off: everyone keeps the lineage (face family) their SteamID derives, but can still pick a head within it and a skin tone")]
	public bool AllowLineageChange;

	[Header("Per Hair Set")]
	public List<Entry> Hair = new List<Entry>();

	public List<Entry> FacialHair = new List<Entry>();

	public List<Entry> Eyebrows = new List<Entry>();

	private static CharacterCreatorManifest instance;

	private static readonly int ColourId = Shader.PropertyToID("_Color");

	private static readonly int DetailColourId = Shader.PropertyToID("_DetailColor");

	private const string HairSetPrefix = "Player.HairSet.";

	public static bool Enabled => false;

	public bool BodyTypeChangeAllowed
	{
		get
		{
			if (!AllowBodyTypeChange)
			{
				return Character.UnlockBodyType;
			}
			return true;
		}
	}

	public bool LineageChangeAllowed
	{
		get
		{
			if (!AllowLineageChange)
			{
				return Character.UnlockLineage;
			}
			return true;
		}
	}

	public static CharacterCreatorManifest Get()
	{
		if ((Object)(object)instance == (Object)null)
		{
			instance = Resources.Load<CharacterCreatorManifest>("CharacterCreatorManifest");
		}
		return instance;
	}

	public void ApplyLocks(ref CharacterAppearance appearance)
	{
		if (!BodyTypeChangeAllowed)
		{
			appearance.gender = -1;
		}
		if (!LineageChangeAllowed)
		{
			appearance.face = -1f;
		}
	}

	public HairColourEntry FindHairColour(HairDye dye)
	{
		for (int i = 0; i < HairColours.Count; i++)
		{
			if (HairColours[i].Matches(dye))
			{
				return HairColours[i];
			}
		}
		return null;
	}

	public void ApplyHairColour(HairDye dye, MaterialPropertyBlock block)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		HairColourEntry hairColourEntry = FindHairColour(dye);
		if (hairColourEntry != null && hairColourEntry.OverrideColours)
		{
			block.SetColor(ColourId, hairColourEntry.Colour);
			block.SetColor(DetailColourId, hairColourEntry.DetailColour);
		}
	}

	public CosmeticEntry FindCosmetic(uint id)
	{
		for (int i = 0; i < Cosmetics.Count; i++)
		{
			if (Cosmetics[i].Id == id)
			{
				return Cosmetics[i];
			}
		}
		return null;
	}

	public void ValidateCosmetics(ref CharacterAppearance appearance, BasePlayer player)
	{
		if (appearance.cosmetics == null)
		{
			return;
		}
		List<uint> list = new List<uint>(appearance.cosmetics.Length);
		for (int i = 0; i < appearance.cosmetics.Length; i++)
		{
			CosmeticEntry cosmeticEntry = FindCosmetic(appearance.cosmetics[i]);
			if (cosmeticEntry != null && cosmeticEntry.ValidForPlayer(player))
			{
				list.Add(appearance.cosmetics[i]);
			}
		}
		if (list.Count != appearance.cosmetics.Length)
		{
			appearance.cosmetics = ((list.Count == 0) ? null : list.ToArray());
		}
	}

	public List<Entry> GetHair(HairType type)
	{
		return type switch
		{
			HairType.Head => Hair, 
			HairType.Facial => FacialHair, 
			HairType.Eyebrow => Eyebrows, 
			_ => null, 
		};
	}

	public static string GetHairShortname(HairSet set)
	{
		if ((Object)(object)set == (Object)null)
		{
			return "bald";
		}
		string name = ((Object)set).name;
		if (!name.StartsWith("Player.HairSet."))
		{
			return name;
		}
		return name.Substring("Player.HairSet.".Length);
	}

	public static string GetHairIconName(HairType type, bool female, string shortname)
	{
		string text = type switch
		{
			HairType.Facial => "facialhair", 
			HairType.Eyebrow => "eyebrow", 
			_ => "hair", 
		};
		return text + "_" + (female ? "female" : "male") + "_" + shortname;
	}

	public Entry Find(List<Entry> list, string shortname)
	{
		if (list == null)
		{
			return null;
		}
		foreach (Entry item in list)
		{
			if (item.Shortname == shortname)
			{
				return item;
			}
		}
		return null;
	}
}
