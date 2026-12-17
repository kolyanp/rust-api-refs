using UnityEngine;

public class ItemModSculptableRock : ItemModAssociatedEntity<SculptableRockCarving>
{
	protected override bool AllowNullParenting => true;

	protected override void OnAssociatedItemCreated(SculptableRockCarving carving)
	{
		base.OnAssociatedItemCreated(carving);
		carving.limitNetworking = true;
	}

	public override void OnChanged(Item item)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		base.OnChanged(item);
		if (item.isServer && item.instanceData != null && item.GetHeldEntity() is SculptableRock sculptableRock)
		{
			sculptableRock.Carving = new EntityRef<SculptableRockCarving>(item.instanceData.subEntity);
		}
	}

	public override void OnParentChanged(Item item)
	{
		base.OnParentChanged(item);
		if (item.isServer && ItemModAssociatedEntity<SculptableRockCarving>.GetAssociatedEntity(item, out var result))
		{
			if (result.OwnerID == 0L && result.GetParentEntity() is BasePlayer basePlayer)
			{
				result.OwnerID = basePlayer.userID;
			}
			NetworkOnceHeld(result);
		}
	}

	public override void OnMovedToWorld(Item item)
	{
		base.OnMovedToWorld(item);
		if (item.isServer && ItemModAssociatedEntity<SculptableRockCarving>.GetAssociatedEntity(item, out var result))
		{
			NetworkOnceHeld(result);
		}
	}

	private static void NetworkOnceHeld(SculptableRockCarving carving)
	{
		if (carving.limitNetworking && (Object)(object)carving.GetParentEntity() != (Object)null)
		{
			carving.limitNetworking = false;
		}
	}
}
