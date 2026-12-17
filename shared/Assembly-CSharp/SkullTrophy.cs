using Facepunch;
using ProtoBuf;
using Rust.UI;
using UnityEngine;
using ntw.CurvedTextMeshPro;

public class SkullTrophy : StorageContainer
{
	public RustText NameText;

	public PanelsWorldText PrintedName;

	public TextProOnACircle CircleModifier;

	public int AngleModifierMinCharCount = 3;

	public int AngleModifierMaxCharCount = 20;

	public int AngleModifierMinArcAngle = 20;

	public int AngleModifierMaxArcAngle = 45;

	public float SunsetTime = 18f;

	public float SunriseTime = 5f;

	public MeshRenderer SkullRenderer;

	public MeshLOD SkullLOD;

	public Material[] DaySkull;

	public Material[] NightSkull;

	public Material[] NoSkull;

	public const Flags HasSkull = Flags.Reserved1;

	public override void OnItemAddedOrRemoved(Item item, bool added, BasePlayer sourcePlayer)
	{
		base.OnItemAddedOrRemoved(item, added, sourcePlayer);
		using FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate_Flags);
		flagsUpdateScope.Set(Flags.Reserved1, inventory.GetSlot(0) != null);
	}

	public override void Save(SaveInfo info)
	{
		base.Save(info);
		if (!info.forDisk)
		{
			if (inventory != null && inventory.itemList.Count == 1)
			{
				info.msg.skullTrophy = Pool.Get<SkullTrophy>();
				info.msg.skullTrophy.playerName = inventory.itemList[0].GetName(false);
				info.msg.skullTrophy.streamerName = inventory.itemList[0].GetName(true);
			}
			else if (info.msg.skullTrophy != null)
			{
				info.msg.skullTrophy.playerName = string.Empty;
				info.msg.skullTrophy.streamerName = string.Empty;
			}
		}
	}
}
