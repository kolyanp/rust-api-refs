using UnityEngine;

public class ConstructionSkin_CustomDetail : ConstructionSkin
{
	[ColorDatasetIdentifier]
	public string colorDatasetIdentifier;

	public EntityColorSwapLookup.ColorDataset colorDataset
	{
		get
		{
			if (!EntityColorSwapLookup.instance.TryGetColorDataset(colorDatasetIdentifier, out var result))
			{
				return null;
			}
			return result;
		}
	}

	public override uint GetStartingDetailColor(uint preferredColorId)
	{
		EntityColorSwapLookup.ColorDataset colorDataset = this.colorDataset;
		if (colorDataset == null)
		{
			return 0u;
		}
		if (colorDataset.IsValidId(preferredColorId))
		{
			return preferredColorId;
		}
		return (uint)Random.Range(1, colorDataset.count + 1);
	}

	public override uint GetPreferredColorId(BasePlayer player)
	{
		return colorDataset?.GetPlayerPreference(player) ?? 0;
	}
}
