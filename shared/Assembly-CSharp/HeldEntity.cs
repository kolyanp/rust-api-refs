using System;
using System.Collections.Generic;
using ConVar;
using Facepunch;
using Network;
using ProtoBuf;
using UnityEngine;
using UnityEngine.Assertions;

public class HeldEntity : BaseEntity
{
	[Serializable]
	public struct HoldInfo
	{
		public bool UseCustomSpineOffset;

		public Vector3 CustomSpineOffset;

		public Vector3 ShieldBoneArmRotationAdditive;
	}

	[Serializable]
	public class HolsterInfo
	{
		public enum HolsterSlot
		{
			BACK,
			RIGHT_THIGH,
			LEFT_THIGH,
			BACK_SHIELD
		}

		public enum BackpackSlot
		{
			LEFT,
			RIGHT
		}

		public HolsterSlot slot;

		public BackpackSlot backpackSlot;

		public bool displayWhenHolstered;

		public string holsterBone = "spine3";

		public Vector3 holsterOffset;

		public Vector3 holsterRotationOffset;

		public Vector3 backpackHolsterOffset;

		public Vector3 backpackHolsterRotationOffset;

		public Quaternion holsterRotationOffsetQ
		{
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0013: Unknown result type (might be due to invalid IL or missing references)
				//IL_0018: Unknown result type (might be due to invalid IL or missing references)
				if (!(holsterRotationOffset == Vector3.zero))
				{
					return Quaternion.Euler(holsterRotationOffset);
				}
				return Quaternion.identity;
			}
		}

		public Quaternion backpackHolsterRotationOffsetQ
		{
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0013: Unknown result type (might be due to invalid IL or missing references)
				//IL_0018: Unknown result type (might be due to invalid IL or missing references)
				if (!(backpackHolsterRotationOffset == Vector3.zero))
				{
					return Quaternion.Euler(backpackHolsterRotationOffset);
				}
				return Quaternion.identity;
			}
		}
	}

	public static class HeldEntityFlags
	{
		public const Flags Deployed = Flags.Reserved4;

		public const Flags LightsOn = Flags.Reserved5;

		public const Flags ShieldEquipped = Flags.Reserved13;
	}

	public enum heldEntityVisState
	{
		UNSET,
		Invis,
		Hand,
		Holster,
		GenericVis
	}

	private static int param_deploy = Animator.StringToHash("deploy");

	public Animator worldModelAnimator;

	public SoundDefinition thirdPersonDeploySound;

	public SoundDefinition thirdPersonAimSound;

	public SoundDefinition thirdPersonAimEndSound;

	public bool hideViewmodel;

	public const Flags Flag_ForceVisible = Flags.Reserved8;

	[Header("Held Entity")]
	public string handBone = "r_prop";

	public AnimatorOverrideController HoldAnimationOverride;

	public HoldInfo holdInfo;

	public bool isBuildingTool;

	public bool canBeUsedWithShield;

	[ReadOnly]
	public bool ForwardSignalsFromPlayer;

	public BasePlayer forcedOwner;

	public bool useOwnerForward = true;

	public bool CanSetLightsOn;

	[Tooltip("Hold poses push the owner's arms out past their bounds, so antihack forgives arm hits along their view by antihack.limbreach")]
	public bool extendsLimbReach;

	public HolsterInfo holsterInfo;

	[Header("Camera")]
	public BasePlayer.CameraMode HeldCameraMode;

	[Header("Hostility")]
	public float hostileScore;

	public Vector3 FirstPersonArmOffset;

	public Vector3 FirstPersonArmRotation;

	[Range(0f, 1f)]
	public float FirstPersonRotationStrength = 1f;

	[Header("Attachments")]
	public Transform AttachmentAnchor;

	private Item cachedItem;

	public bool holsterVisible;

	public bool genericVisible;

	private heldEntityVisState currentVisState;

	public ItemId ownerItemUID;

	public bool hostile => hostileScore > 0f;

	public virtual Transform MuzzleTransform => null;

	public virtual ItemModWearable WearableWhileEquipped => null;

	public virtual bool IsShield => false;

	protected bool UsingInfiniteAmmoCheat
	{
		get
		{
			BasePlayer ownerPlayer = GetOwnerPlayer();
			if ((Object)(object)ownerPlayer == (Object)null || (!ownerPlayer.IsAdmin && !ownerPlayer.IsDeveloper))
			{
				return false;
			}
			return ownerPlayer.GetInfoBool("player.infiniteammo", defaultVal: false);
		}
	}

	public virtual bool IsUsableByTurret => false;

	public override bool OnRpcMessage(BasePlayer player, uint rpc, Message msg)
	{
		using (TimeWarning.New("HeldEntity.OnRpcMessage"))
		{
		}
		return base.OnRpcMessage(player, rpc, msg);
	}

	public void SendPunch(Vector3 amount, float duration)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		ClientRPC(RpcTarget.Player("CL_Punch", GetOwnerPlayer()), amount, duration);
	}

	public bool LightsOn()
	{
		return HasFlag(Flags.Reserved5);
	}

	public bool IsDeployed()
	{
		return HasFlag(Flags.Reserved4);
	}

	public bool HasShieldEquipped()
	{
		return HasFlag(Flags.Reserved13);
	}

	public BasePlayer GetOwnerPlayer()
	{
		if ((Object)(object)forcedOwner != (Object)null)
		{
			return forcedOwner;
		}
		BaseEntity baseEntity = GetParentEntity();
		if (!baseEntity.IsValid())
		{
			return null;
		}
		BasePlayer basePlayer = baseEntity.ToPlayer();
		if ((Object)(object)basePlayer == (Object)null)
		{
			return null;
		}
		if (basePlayer.IsDead())
		{
			return null;
		}
		return basePlayer;
	}

	public bool TryGetOwner(out BaseEntity owner)
	{
		owner = null;
		BaseEntity baseEntity = GetParentEntity();
		if (!baseEntity.IsValid())
		{
			return false;
		}
		BaseCombatEntity baseCombatEntity = baseEntity as BaseCombatEntity;
		if ((Object)(object)baseCombatEntity == (Object)null)
		{
			return false;
		}
		if (baseCombatEntity.IsDead())
		{
			return false;
		}
		owner = baseCombatEntity;
		return true;
	}

	public bool TryGetOwnerPlayer(out BasePlayer ownerPlayer)
	{
		ownerPlayer = GetOwnerPlayer();
		return (Object)(object)ownerPlayer != (Object)null;
	}

	public Connection GetOwnerConnection()
	{
		BasePlayer ownerPlayer = GetOwnerPlayer();
		if ((Object)(object)ownerPlayer == (Object)null)
		{
			return null;
		}
		if (ownerPlayer.net == null)
		{
			return null;
		}
		return ownerPlayer.net.connection;
	}

	public Item GetCachedItem()
	{
		return cachedItem;
	}

	public void OnItemChanged(Item item)
	{
		cachedItem = item;
	}

	public virtual bool CanBeUsedWithShield()
	{
		return canBeUsedWithShield;
	}

	public virtual void SetOwnerPlayer(BasePlayer player)
	{
		Assert.IsTrue(isServer, "Should be server!");
		Assert.IsTrue(player.isServer, "Player should be serverside!");
		TransformEx.Identity(((Component)this).gameObject);
		SetParent(player, handBone);
		if (!IsShield)
		{
			SetHeld(bHeld: false);
		}
	}

	public virtual void ClearOwnerPlayer()
	{
		Assert.IsTrue(isServer, "Should be server!");
		SetHeld(bHeld: false);
		SetParent(null);
	}

	public virtual void SetVisibleWhileHolstered(bool visible)
	{
		if (holsterInfo.displayWhenHolstered)
		{
			holsterVisible = visible;
			genericVisible = false;
			UpdateHeldItemVisibility();
		}
	}

	public virtual void SetGenericVisible(bool wantsVis)
	{
		genericVisible = wantsVis;
		using (FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate))
		{
			flagsUpdateScope.Set(Flags.Reserved8, wantsVis);
		}
		UpdateHeldItemVisibility();
	}

	public uint GetBone(string bone)
	{
		return StringPool.Get(bone);
	}

	public virtual void SetLightsOn(bool isOn)
	{
		using FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate);
		flagsUpdateScope.Set(Flags.Reserved5, isOn);
	}

	public void UpdateHeldItemVisibility()
	{
		bool flag = false;
		if (!genericVisible && Object.op_Implicit((Object)(object)GetOwnerPlayer()))
		{
			bool flag2 = (Object)(object)GetOwnerPlayer().GetHeldEntity() == (Object)(object)this || (IsShield && IsDeployed());
			if (!ConVar.Server.showHolsteredItems && !flag2)
			{
				flag = UpdateVisiblity_Invis();
			}
			else if (flag2)
			{
				flag = UpdateVisibility_Hand();
			}
			else
			{
				flag = ((!holsterVisible) ? UpdateVisiblity_Invis() : UpdateVisiblity_Holster());
			}
		}
		else if (genericVisible)
		{
			flag = UpdateVisibility_GenericVis();
		}
		else if (!genericVisible)
		{
			flag = UpdateVisiblity_Invis();
		}
		if (flag)
		{
			SendNetworkUpdate();
		}
	}

	public bool UpdateVisibility_Hand()
	{
		if (currentVisState == heldEntityVisState.Hand)
		{
			return false;
		}
		currentVisState = heldEntityVisState.Hand;
		limitNetworking = false;
		using (FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate))
		{
			flagsUpdateScope.Set(Flags.Disabled, b: false);
		}
		SetParent(GetOwnerPlayer(), GetBone(handBone));
		return true;
	}

	public bool UpdateVisibility_GenericVis()
	{
		if (currentVisState == heldEntityVisState.GenericVis)
		{
			return false;
		}
		currentVisState = heldEntityVisState.GenericVis;
		limitNetworking = false;
		using (FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate))
		{
			flagsUpdateScope.Set(Flags.Disabled, b: false);
		}
		return true;
	}

	public bool UpdateVisiblity_Holster()
	{
		if (currentVisState == heldEntityVisState.Holster)
		{
			return false;
		}
		currentVisState = heldEntityVisState.Holster;
		limitNetworking = false;
		using (FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate))
		{
			flagsUpdateScope.Set(Flags.Disabled, b: false);
		}
		SetParent(GetOwnerPlayer(), GetBone(holsterInfo.holsterBone));
		return true;
	}

	public bool UpdateVisiblity_Invis()
	{
		if (currentVisState == heldEntityVisState.Invis)
		{
			return false;
		}
		currentVisState = heldEntityVisState.Invis;
		SetParent(GetOwnerPlayer(), GetBone(handBone));
		limitNetworking = true;
		using (FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate))
		{
			flagsUpdateScope.Set(Flags.Disabled, b: true);
		}
		return true;
	}

	public virtual void SetHeld(bool bHeld)
	{
		Assert.IsTrue(isServer, "Should be server!");
		using (FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.Local))
		{
			bool flag = HasFlag(Flags.Reserved4);
			flagsUpdateScope.Set(Flags.Reserved4, bHeld);
			if (!bHeld)
			{
				UpdateVisiblity_Invis();
			}
			if (flag | bHeld)
			{
				UpdateShieldState(bHeld && CanBeUsedWithShield());
			}
			limitNetworking = !bHeld;
			flagsUpdateScope.Set(Flags.Disabled, !bHeld);
		}
		SendNetworkUpdate();
		OnHeldChanged();
	}

	protected virtual bool CanDeployShield()
	{
		return true;
	}

	public void UpdateShieldState(bool bHeld)
	{
		BasePlayer ownerPlayer = GetOwnerPlayer();
		if ((Object)(object)ownerPlayer == (Object)null)
		{
			return;
		}
		using FlagsUpdateScope flagsUpdateScope = StartSetFlags(FlagsUpdateMode.SendNetworkUpdate);
		Item anyBackpack = ownerPlayer.inventory.GetAnyBackpack();
		ItemModShield itemModShield = default;
		if (anyBackpack != null && ((Component)anyBackpack.info).TryGetComponent<ItemModShield>(ref itemModShield))
		{
			HeldEntity heldEntity = anyBackpack.GetHeldEntity() as HeldEntity;
			if (anyBackpack.isBroken)
			{
				bHeld = false;
			}
			if ((CanBeUsedWithShield() & bHeld) && CanDeployShield() && (Object)(object)heldEntity != (Object)null && !ownerPlayer.WantsShieldOnBack())
			{
				using (FlagsUpdateScope flagsUpdateScope2 = heldEntity.StartSetFlags(FlagsUpdateMode.SendNetworkUpdate))
				{
					heldEntity.UpdateVisibility_Hand();
					flagsUpdateScope2.Set(Flags.Reserved4, b: true);
					flagsUpdateScope.Set(Flags.Reserved13, b: true);
					return;
				}
			}
			if ((Object)(object)heldEntity != (Object)null)
			{
				heldEntity.UpdateVisiblity_Holster();
				using (FlagsUpdateScope flagsUpdateScope3 = heldEntity.StartSetFlags(FlagsUpdateMode.SendNetworkUpdate))
				{
					flagsUpdateScope3.Set(Flags.Reserved4, b: false);
				}
				flagsUpdateScope.Set(Flags.Reserved13, b: false);
			}
		}
		else
		{
			flagsUpdateScope.Set(Flags.Reserved13, b: false);
		}
	}

	public virtual void OnHeldChanged()
	{
	}

	public virtual bool CanBeUsedInWater()
	{
		return false;
	}

	public virtual bool BlocksGestures()
	{
		return false;
	}

	protected Item GetOwnerItem()
	{
		return GetOwnerItem(GetOwnerPlayer());
	}

	protected Item GetOwnerItem(BasePlayer ownerPlayer)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)ownerPlayer == (Object)null || ownerPlayer.inventory == null)
		{
			return null;
		}
		return ownerPlayer.inventory.FindItemByUID(ownerItemUID);
	}

	public override Item GetItem()
	{
		return GetOwnerItem();
	}

	public ItemDefinition GetOwnerItemDefinition()
	{
		Item ownerItem = GetOwnerItem();
		if (ownerItem == null)
		{
			Debug.LogWarning((object)"GetOwnerItem - null!", (Object)(object)this);
			return null;
		}
		return ownerItem.info;
	}

	public ItemDefinition GetOwnerItemDefinition(BasePlayer ownerPlayer)
	{
		return GetOwnerItem(ownerPlayer)?.info;
	}

	public virtual void CollectedForCrafting(Item item, BasePlayer crafter)
	{
	}

	public virtual void ReturnedFromCancelledCraft(Item item, BasePlayer crafter)
	{
	}

	public virtual void ServerCommand(Item item, string command, BasePlayer player)
	{
	}

	public virtual void SetupHeldEntity(Item item)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		ownerItemUID = item.uid;
		InitOwnerPlayer();
	}

	public override void PostServerLoad()
	{
		InitOwnerPlayer();
	}

	private void InitOwnerPlayer()
	{
		BasePlayer ownerPlayer = GetOwnerPlayer();
		if ((Object)(object)ownerPlayer != (Object)null)
		{
			SetOwnerPlayer(ownerPlayer);
		}
		else
		{
			ClearOwnerPlayer();
		}
	}

	public override void Save(SaveInfo info)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		base.Save(info);
		info.msg.heldEntity = Pool.Get<HeldEntity>();
		info.msg.heldEntity.itemUID = ownerItemUID;
	}

	public void DestroyThis()
	{
		GetOwnerItem()?.Remove();
	}

	protected bool HasItemAmount()
	{
		Item ownerItem = GetOwnerItem();
		if (ownerItem != null)
		{
			return ownerItem.amount > 0;
		}
		return false;
	}

	protected bool UseItemAmount(int iAmount, bool reduceItemOwnership = true)
	{
		if (iAmount <= 0)
		{
			return false;
		}
		Item ownerItem = GetOwnerItem();
		if (ownerItem == null)
		{
			ClientRPC(RpcTarget.NetworkGroup("Client_OnPreDestroyViaItemSpent"));
			DestroyThis();
			return true;
		}
		ownerItem.amount -= iAmount;
		ownerItem.MarkDirty();
		if (reduceItemOwnership)
		{
			ownerItem.ReduceItemOwnership(iAmount);
		}
		if (ownerItem.amount <= 0)
		{
			ClientRPC(RpcTarget.NetworkGroup("Client_OnPreDestroyViaItemSpent"));
			DestroyThis();
			return true;
		}
		return false;
	}

	public void ServerUse()
	{
		ServerUse(HeldEntityServerUseParams.Default);
	}

	public virtual void ServerUse(HeldEntityServerUseParams parameters)
	{
	}

	public virtual void ServerTick(BasePlayer byPlayer)
	{
	}

	public float AntiHackLimbReach()
	{
		if (!extendsLimbReach)
		{
			return 0f;
		}
		return ConVar.AntiHack.limbreach;
	}

	public override void SwitchParent(BaseEntity ent)
	{
	}

	public override void OnParentChanging(BaseEntity oldParent, BaseEntity newParent)
	{
		base.OnParentChanging(oldParent, newParent);
		shouldFilterSubscribers = newParent is BasePlayer basePlayer && basePlayer.isInvisible;
	}

	protected override NetworkGroupSubscribers GetFilteredSubscribers(List<Connection> subscribers)
	{
		if (GetParentEntity() is BasePlayer { isInvisible: not false } basePlayer)
		{
			return basePlayer.GetShouldNetworkToConnections(subscribers);
		}
		return base.GetFilteredSubscribers(subscribers);
	}

	public virtual bool IsInstrument()
	{
		return false;
	}

	public override void Load(LoadInfo info)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		base.Load(info);
		if (info.msg.heldEntity != null)
		{
			ownerItemUID = info.msg.heldEntity.itemUID;
		}
	}
}
