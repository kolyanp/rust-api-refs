using System;
using ConVar;
using Network;
using UnityEngine;
using UnityEngine.Assertions;

public class TattooChair : BaseChair
{
	public const Flags Flag_CanStartTattooSession = Flags.Reserved3;

	public const Flags Flag_TattooGunActive = Flags.Reserved4;

	public SoundDefinition gunLoop3PDef;

	private TattooStoolMountable stool;

	public TattooStoolMountable Stool
	{
		get
		{
			if ((Object)(object)stool == (Object)null)
			{
				stool = children.Find((BaseEntity child) => child is TattooStoolMountable) as TattooStoolMountable;
			}
			return stool;
		}
	}

	public override bool OnRpcMessage(BasePlayer player, uint rpc, Message msg)
	{
		using (TimeWarning.New("TattooChair.OnRpcMessage"))
		{
			if (rpc == 3010480981u && (Object)(object)player != (Object)null)
			{
				Assert.IsTrue(player.isServer, "SV_RPC Message is using a clientside player!");
				if (Global.developer > 2)
				{
					Debug.Log((object)("SV_RPCMessage: " + ((object)player)?.ToString() + " - RPC_StartTattooSession"));
				}
				using (TimeWarning.New("RPC_StartTattooSession"))
				{
					using (TimeWarning.New("Conditions"))
					{
						if (!RPC_Server.CallsPerSecond.Test(3010480981u, "RPC_StartTattooSession", this, player, 1uL))
						{
							return true;
						}
						if (!RPC_Server.MaxDistance.Test(3010480981u, "RPC_StartTattooSession", this, player, 3f))
						{
							return true;
						}
					}
					try
					{
						using (TimeWarning.New("Call"))
						{
							RPCMessage msg2 = new RPCMessage
							{
								connection = msg.connection,
								player = player,
								read = msg.read
							};
							RPC_StartTattooSession(msg2);
						}
					}
					catch (Exception ex)
					{
						Debug.LogException(ex);
						player.Kick("RPC Error in RPC_StartTattooSession");
					}
				}
				return true;
			}
		}
		return base.OnRpcMessage(player, rpc, msg);
	}

	public override bool ShowHolsteredItemsOnBack()
	{
		return false;
	}

	protected override bool ShouldDisplayPickupOption(BasePlayer player)
	{
		if ((Object)(object)Stool == (Object)null || !Stool.AnyMounted())
		{
			return base.ShouldDisplayPickupOption(player);
		}
		return false;
	}

	[RPC_Server]
	[RPC_Server.MaxDistance(3f)]
	[RPC_Server.CallsPerSecond(1uL)]
	public void RPC_StartTattooSession(RPCMessage msg)
	{
		if (!((Object)(object)Stool == (Object)null) && !((Object)(object)Stool.GetMounted() != (Object)(object)msg.player))
		{
			TryStartTattooSession();
		}
	}

	public void TryStartTattooSession()
	{
		BasePlayer mounted = GetMounted();
		if (!((Object)(object)mounted == (Object)null) && !((Object)(object)Stool == (Object)null))
		{
			BasePlayer mounted2 = Stool.GetMounted();
			if (!((Object)(object)mounted2 == (Object)null))
			{
				mounted.StartTattooSession(mounted2);
				UpdateTattooSessionFlag();
			}
		}
	}

	public override void OnPlayerMounted()
	{
		base.OnPlayerMounted();
		GetMounted().inventory.UpdatedVisibleHolsteredItems();
		TryStartTattooSession();
	}

	public override void OnPlayerDismounted(BasePlayer player)
	{
		base.OnPlayerDismounted(player);
		player.inventory.UpdatedVisibleHolsteredItems();
		player.RequestEndTattooSession();
		UpdateTattooSessionFlag();
	}

	public void UpdateTattooSessionFlag()
	{
		BasePlayer mounted = GetMounted();
		using FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate);
		flagsUpdateScope.Set(Flags.Reserved3, (Object)(object)mounted != (Object)null && !mounted.HasTattooArtist() && (Object)(object)Stool != (Object)null && Stool.AnyMounted());
		if ((Object)(object)mounted == (Object)null || !mounted.HasTattooArtist())
		{
			flagsUpdateScope.Set(Flags.Reserved4, b: false);
		}
	}

	public void SetGunActive(bool active)
	{
		BasePlayer mounted = GetMounted();
		bool b = active && (Object)(object)mounted != (Object)null && mounted.HasTattooArtist();
		using FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate);
		flagsUpdateScope.Set(Flags.Reserved4, b);
	}
}
