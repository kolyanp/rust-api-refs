using Facepunch;
using ProtoBuf;
using UnityEngine;

public class SprayCanColorChangeEntityComponent : EntityComponent<BaseEntity>, ISprayCanColorable
{
	[ColorDatasetIdentifier]
	public string colorDatasetIdentifier;

	public Renderer[] renderersToApplyColor;

	public uint colorId { get; private set; }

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

	public override void OnEntityDeployed(BaseEntity parent, BasePlayer deployedBy, Item fromItem)
	{
		base.OnEntityDeployed(parent, deployedBy, fromItem);
		ApplyPlayerPreference(deployedBy);
	}

	public void ApplyPlayerPreference(BasePlayer player)
	{
		EntityColorSwapLookup.ColorDataset colorDataset = this.colorDataset;
		if (colorDataset != null)
		{
			uint playerPreference = colorDataset.GetPlayerPreference(player);
			if (playerPreference != 0)
			{
				SetColorId(playerPreference);
			}
		}
	}

	public void SetColorId(uint newColorId)
	{
		if (newColorId != colorId)
		{
			EntityColorSwapLookup.ColorDataset colorDataset = this.colorDataset;
			if (colorDataset != null && (newColorId == 0 || colorDataset.IsValidId(newColorId)))
			{
				colorId = newColorId;
				baseEntity.SendNetworkUpdateImmediate();
			}
		}
	}

	public override void SaveComponent(BaseNetworkable.SaveInfo info)
	{
		base.SaveComponent(info);
		if (colorId != 0)
		{
			info.msg.simpleUint = Pool.Get<SimpleUInt>();
			info.msg.simpleUint.value = colorId;
		}
	}

	public override void LoadComponent(BaseNetworkable.LoadInfo info)
	{
		base.LoadComponent(info);
		_ = colorId;
		colorId = info.msg.simpleUint?.value ?? 0;
	}
}
