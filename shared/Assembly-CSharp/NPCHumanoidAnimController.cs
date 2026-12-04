using Network;
using UnityEngine;

public class NPCHumanoidAnimController : EntityComponent<BaseEntity>
{
	public Animator animator;

	[Tooltip("Largest turn in degrees the spine takes to bring the weapon onto the look direction, the server never looks further than 90 from the body.")]
	[SerializeField]
	private float maxWeaponAimCorrection = 90f;

	[Tooltip("Seconds the weapon aim correction takes to settle, long enough to keep the recoil kick of each shot.")]
	[SerializeField]
	private float weaponAimSmoothing = 0.15f;

	[Tooltip("Seconds the weapon aim correction takes to blend in or out when aiming starts, stops or a reload plays.")]
	[SerializeField]
	private float weaponAimBlendTime = 0.25f;

	public bool IsAiming
	{
		get
		{
			return (baseEntity.flags & BaseEntity.Flags.Reserved3) == BaseEntity.Flags.Reserved3;
		}
		set
		{
			using BaseEntity.FlagsUpdateScope flagsUpdateScope = baseEntity.StartSetFlags(BaseEntity.FlagsUpdateMode.SendNetworkUpdate);
			flagsUpdateScope.Set(BaseEntity.Flags.Reserved3, value);
		}
	}

	public bool IsRelaxed
	{
		get
		{
			return (baseEntity.flags & BaseEntity.Flags.Reserved4) == BaseEntity.Flags.Reserved4;
		}
		set
		{
			using BaseEntity.FlagsUpdateScope flagsUpdateScope = baseEntity.StartSetFlags(BaseEntity.FlagsUpdateMode.SendNetworkUpdate);
			flagsUpdateScope.Set(BaseEntity.Flags.Reserved4, value);
		}
	}

	public bool IsCrouching
	{
		get
		{
			return (baseEntity.flags & BaseEntity.Flags.Reserved5) == BaseEntity.Flags.Reserved5;
		}
		set
		{
			using BaseEntity.FlagsUpdateScope flagsUpdateScope = baseEntity.StartSetFlags(BaseEntity.FlagsUpdateMode.SendNetworkUpdate);
			flagsUpdateScope.Set(BaseEntity.Flags.Reserved5, value);
		}
	}

	public override bool OnRpcMessage(BasePlayer player, uint rpc, Message msg)
	{
		using (TimeWarning.New("NPCHumanoidAnimController.OnRpcMessage"))
		{
		}
		return base.OnRpcMessage(player, rpc, msg);
	}
}
