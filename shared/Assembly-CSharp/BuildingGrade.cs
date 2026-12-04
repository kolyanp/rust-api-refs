using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Building Grade")]
public class BuildingGrade : ScriptableObject
{
	public enum Enum
	{
		None = -1,
		Twigs,
		Wood,
		Stone,
		Metal,
		TopTier,
		Count
	}

	public Enum type;

	public ulong skin;

	public bool enabledInStandalone;

	[Tooltip("Will bypass the inventory check if this is enabled, allowing anyone to craft this item, enabledInStandalone will still need to be true")]
	public bool alwaysUnlock;

	public float baseHealth;

	public List<ItemAmount> baseCost;

	public PhysicsMaterial physicMaterial;

	public ProtectionProperties damageProtecton;

	public bool supportsColourChange;

	public BaseEntity.Menu.Option upgradeMenu;

	public const string ValidCommandNames = "Valid skins are:\ntwig\nwood | frontier | gingerbread\nstone | adobe | brick | brutalist | jungle | crypt\nmetal | shipping | scrapking\nhqm | space";

	public static string FindNameFromCommand(string name)
	{
		switch (name?.ToLowerInvariant())
		{
		case "twig":
		case "0":
			return "twigs";
		case "wood":
		case "1":
			return "wood";
		case "stone":
		case "2":
			return "stone";
		case "metal":
		case "sheetmetal":
		case "3":
			return "metal";
		case "hqm":
		case "armored":
		case "armoured":
		case "4":
			return "toptier";
		case "adobe":
			return "adobe";
		case "shipping":
		case "shippingcontainer":
		case "container":
			return "shipping_container";
		case "scrap":
		case "scrapking":
			return "scrap_king";
		case "brutal":
		case "brutalist":
			return "brutalist";
		case "brick":
			return "brick";
		case "jungle":
		case "jungleruin":
			return "jungle";
		case "crypt":
			return "crypt";
		case "frontier":
		case "legacy":
			return "frontier";
		case "gingerbread":
			return "gingerbread";
		case "space":
		case "spacestation":
			return "space_station";
		default:
			return null;
		}
	}
}
