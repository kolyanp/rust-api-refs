using UnityEngine;

public class TattooStoolMountable : BaseMountable
{
	public GameObject TattooGunModel;

	private TattooChair chair;

	public TattooChair Chair
	{
		get
		{
			if ((Object)(object)chair == (Object)null)
			{
				chair = GetParentEntity() as TattooChair;
			}
			return chair;
		}
	}

	public override void OnPlayerMounted()
	{
		base.OnPlayerMounted();
		Chair.TryStartTattooSession();
	}

	public override void OnPlayerDismounted(BasePlayer player)
	{
		base.OnPlayerDismounted(player);
		Chair.GetMounted()?.RequestEndTattooSession();
		Chair.UpdateTattooSessionFlag();
	}
}
