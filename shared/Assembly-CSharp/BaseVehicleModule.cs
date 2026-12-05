using System;
using System.Collections.Generic;
using ConVar;
using Facepunch;
using Network;
using ProtoBuf;
using Rust;
using Rust.Modular;
using UnityEngine;
using UnityEngine.Assertions;

public class BaseVehicleModule : BaseVehicle, IPrefabPreProcess
{
	public enum VisualGroup
	{
		None,
		Engine,
		Cabin,
		Flatbed
	}

	[Serializable]
	public class LODLevel
	{
		public Renderer[] renderers;
	}

	[NonSerialized]
	public Item AssociatedItemInstance;

	private TimeSince timeSinceItemLockRefresh;

	private const float TIME_BETWEEN_LOCK_REFRESH = 1f;

	[Header("Vehicle Module")]
	[SerializeField]
	private Transform centreOfMassTransform;

	[SerializeField]
	private float mass = 100f;

	public VisualGroup visualGroup;

	[SerializeField]
	[HideInInspector]
	private VehicleLight[] lights;

	[SerializeField]
	[HideInInspector]
	private NPCMountable npcMountable;

	public LODLevel[] lodRenderers;

	[SerializeField]
	[HideInInspector]
	private List<ConditionalObject> conditionals;

	[Header("Trigger Parent")]
	[SerializeField]
	private TriggerParent[] triggerParents;

	[Header("Sliding Components")]
	[SerializeField]
	private VehicleModuleSlidingComponent[] slidingComponents;

	[SerializeField]
	protected VehicleModuleButtonComponent[] buttonComponents;

	private TimeSince TimeSinceAddedToVehicle;

	private float prevRefreshHealth = -1f;

	private bool prevRefreshVehicleIsDead;

	private bool prevRefreshVehicleIsLockable;

	private int[] conditionalBits;

	public bool PropagateDamage { get; private set; } = true;

	public NPCMountable NPCMountable => npcMountable;

	public BaseModularVehicle Vehicle { get; private set; }

	public int FirstSocketIndex { get; private set; } = -1;

	public Vector3 CentreOfMass
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return centreOfMassTransform.localPosition;
		}
	}

	public float Mass => mass;

	public NetworkableId ID
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return net.ID;
		}
	}

	public bool IsOnAVehicle => (Object)(object)Vehicle != (Object)null;

	public ItemDefinition AssociatedItemDef => repair.itemTarget;

	public virtual bool HasSeating => false;

	public virtual bool HasAnEngine => false;

	public override bool OnRpcMessage(BasePlayer player, uint rpc, Message msg)
	{
		using (TimeWarning.New("BaseVehicleModule.OnRpcMessage"))
		{
			if (rpc == 2683376664u && (Object)(object)player != (Object)null)
			{
				Assert.IsTrue(player.isServer, "SV_RPC Message is using a clientside player!");
				if (Global.developer > 2)
				{
					Debug.Log((object)("SV_RPCMessage: " + ((object)player)?.ToString() + " - RPC_Use"));
				}
				using (TimeWarning.New("RPC_Use"))
				{
					using (TimeWarning.New("Conditions"))
					{
						if (!RPC_Server.MaxDistance.Test(2683376664u, "RPC_Use", this, player, 3f))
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
							RPC_Use(msg2);
						}
					}
					catch (Exception ex)
					{
						Debug.LogException(ex);
						player.Kick("RPC Error in RPC_Use");
					}
				}
				return true;
			}
		}
		return base.OnRpcMessage(player, rpc, msg);
	}

	public override void VehicleFixedUpdate()
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		if (!isSpawned || !IsOnAVehicle)
		{
			return;
		}
		using (TimeWarning.New("BaseVehicleModule.VehicleFixedUpdate"))
		{
			base.VehicleFixedUpdate();
			if (Vehicle.IsEditableNow && AssociatedItemInstance != null && TimeSince.op_Implicit(timeSinceItemLockRefresh) > 1f)
			{
				AssociatedItemInstance.LockUnlock(!CanBeMovedNow());
				timeSinceItemLockRefresh = TimeSince.op_Implicit(0f);
			}
			for (int i = 0; i < slidingComponents.Length; i++)
			{
				slidingComponents[i].ServerUpdateTick(this);
			}
		}
	}

	public override void Hurt(HitInfo info)
	{
		if (!IsTransferProtected() && IsOnAVehicle)
		{
			Vehicle.ModuleHurt(this, info);
		}
		base.Hurt(info);
	}

	public override void OnHealthChanged(float oldValue, float newValue)
	{
		base.OnHealthChanged(oldValue, newValue);
		if (!isServer)
		{
			return;
		}
		if (IsOnAVehicle)
		{
			if (Vehicle.IsDead())
			{
				return;
			}
			if (AssociatedItemInstance != null)
			{
				AssociatedItemInstance.condition = Health();
			}
			if (newValue <= 0f)
			{
				Vehicle.ModuleReachedZeroHealth();
			}
		}
		RefreshConditionals(canGib: true);
	}

	public bool CanBeMovedNow()
	{
		if (IsOnAVehicle)
		{
			return CanBeMovedNowOnVehicle();
		}
		return true;
	}

	protected virtual bool CanBeMovedNowOnVehicle()
	{
		return true;
	}

	public virtual Phrase CannotBeMovedNowReason()
	{
		return null;
	}

	public virtual float GetAdjustedDriveForce(float absSpeed, float topSpeed)
	{
		return 0f;
	}

	public void AcceptPropagatedDamage(float amount, DamageType type, BaseEntity attacker = null, bool useProtection = true)
	{
		PropagateDamage = false;
		Hurt(amount, type, attacker, useProtection);
		PropagateDamage = true;
	}

	public override void Die(HitInfo info = null)
	{
	}

	[RPC_Server]
	[RPC_Server.MaxDistance(3f)]
	public void RPC_Use(RPCMessage msg)
	{
		BasePlayer player = msg.player;
		if (!CanBeUsedNowBy(player))
		{
			return;
		}
		string lookingAtColldierName = msg.read.String();
		VehicleModuleSlidingComponent[] array = slidingComponents;
		foreach (VehicleModuleSlidingComponent vehicleModuleSlidingComponent in array)
		{
			if (PlayerIsLookingAtUsable(lookingAtColldierName, vehicleModuleSlidingComponent.interactionColliderName))
			{
				vehicleModuleSlidingComponent.Use(this);
				break;
			}
		}
		VehicleModuleButtonComponent[] array2 = buttonComponents;
		foreach (VehicleModuleButtonComponent vehicleModuleButtonComponent in array2)
		{
			if ((Object)(object)vehicleModuleButtonComponent == (Object)null)
			{
				break;
			}
			if (PlayerIsLookingAtUsable(lookingAtColldierName, vehicleModuleButtonComponent.interactionColliderName))
			{
				vehicleModuleButtonComponent.ServerUse(player, this);
				break;
			}
		}
	}

	public override void AdminKill()
	{
		if (IsOnAVehicle)
		{
			Vehicle.AdminKill();
		}
	}

	public override bool AdminFixUp(int tier)
	{
		if (IsOnAVehicle && Vehicle.IsDead())
		{
			return false;
		}
		return base.AdminFixUp(tier);
	}

	public virtual void OnPlayerDismountedVehicle(BasePlayer player)
	{
	}

	public override void Save(SaveInfo info)
	{
		base.Save(info);
		info.msg.vehicleModule = Pool.Get<VehicleModule>();
		info.msg.vehicleModule.socketIndex = FirstSocketIndex;
	}

	public override void ResetState()
	{
		base.ResetState();
	}

	public override void PreProcess(IPrefabProcessor process, GameObject rootObj, string name, bool serverside, bool clientside, bool bundling)
	{
		base.PreProcess(process, rootObj, name, serverside, clientside, bundling);
		damageRenderer = ((Component)this).GetComponent<DamageRenderer>();
		RefreshParameters(removeMissing: false);
		lights = ((Component)this).GetComponentsInChildren<VehicleLight>();
		npcMountable = ((Component)this).GetComponent<NPCMountable>();
	}

	public override bool SupportsChildDeployables()
	{
		return true;
	}

	public void RefreshParameters(bool removeMissing = true)
	{
		conditionalBits = null;
		for (int num = conditionals.Count - 1; num >= 0; num--)
		{
			ConditionalObject conditionalObject = conditionals[num];
			if ((Object)(object)conditionalObject.gameObject == (Object)null)
			{
				if (removeMissing)
				{
					conditionals.RemoveAt(num);
				}
			}
			else if (conditionalObject.restrictOnHealth)
			{
				conditionalObject.healthRestrictionMin = Mathf.Clamp01(conditionalObject.healthRestrictionMin);
				conditionalObject.healthRestrictionMax = Mathf.Clamp01(conditionalObject.healthRestrictionMax);
			}
			if ((Object)(object)conditionalObject.gameObject != (Object)null)
			{
				Gibbable component = conditionalObject.gameObject.GetComponent<Gibbable>();
				if (component != null)
				{
					component.isConditional = true;
				}
			}
		}
	}

	public override BaseVehicle VehicleParent()
	{
		return GetParentEntity() as BaseVehicle;
	}

	public virtual void ModuleAdded(BaseModularVehicle vehicle, int firstSocketIndex)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		Vehicle = vehicle;
		FirstSocketIndex = firstSocketIndex;
		TimeSinceAddedToVehicle = TimeSince.op_Implicit(0f);
		if (isServer)
		{
			TriggerParent[] array = triggerParents;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].associatedMountable = vehicle;
			}
			SendNetworkUpdate();
		}
		RefreshConditionals(canGib: false);
	}

	public virtual void ModuleRemoved()
	{
		Vehicle = null;
		FirstSocketIndex = -1;
		if (isServer)
		{
			TriggerParent[] array = triggerParents;
			for (int i = 0; i < array.Length; i++)
			{
				array[i].associatedMountable = null;
			}
			SendNetworkUpdate();
		}
	}

	public void OtherVehicleModulesChanged()
	{
		RefreshConditionals(canGib: false);
	}

	public override bool CanBeLooted(BasePlayer player)
	{
		if (!IsOnAVehicle)
		{
			return false;
		}
		return Vehicle.CanBeLooted(player);
	}

	public bool KeycodeEntryBlocked(BasePlayer player)
	{
		if (IsOnAVehicle && Vehicle is ModularCar modularCar)
		{
			return modularCar.KeycodeEntryBlocked(player);
		}
		return false;
	}

	public virtual void OnEngineStateChanged(VehicleEngineController<GroundVehicle>.EngineState oldState, VehicleEngineController<GroundVehicle>.EngineState newState)
	{
		if (!isServer || newState != VehicleEngineController<GroundVehicle>.EngineState.Off)
		{
			return;
		}
		for (int i = 0; i < children.Count; i++)
		{
			if (children[i] is ModularCarRadio modularCarRadio)
			{
				modularCarRadio.TryForceOff();
			}
		}
	}

	public override float MaxHealth()
	{
		if (maxHealthOverride > 0f)
		{
			return maxHealthOverride;
		}
		if ((Object)(object)AssociatedItemDef != (Object)null)
		{
			return AssociatedItemDef.condition.max;
		}
		return base.MaxHealth();
	}

	public override float StartHealth()
	{
		return MaxHealth();
	}

	public int GetNumSocketsTaken()
	{
		if ((Object)(object)AssociatedItemDef == (Object)null)
		{
			return 1;
		}
		return ((Component)AssociatedItemDef).GetComponent<ItemModVehicleModule>().socketsTaken;
	}

	public List<ConditionalObject> GetConditionals()
	{
		List<ConditionalObject> list = new List<ConditionalObject>();
		foreach (ConditionalObject conditional in conditionals)
		{
			if ((Object)(object)conditional.gameObject != (Object)null)
			{
				list.Add(conditional);
			}
		}
		return list;
	}

	public virtual float GetMaxDriveForce()
	{
		return 0f;
	}

	public void RefreshConditionals(bool canGib)
	{
		if (IsDestroyed || !IsOnAVehicle || !Vehicle.HasInited)
		{
			return;
		}
		foreach (ConditionalObject conditional in conditionals)
		{
			RefreshConditional(conditional, canGib);
		}
		prevRefreshHealth = Health();
		prevRefreshVehicleIsDead = Vehicle.IsDead();
		prevRefreshVehicleIsLockable = Vehicle.IsLockable;
		PostConditionalRefresh();
	}

	protected virtual void PostConditionalRefresh()
	{
	}

	private void RefreshConditional(ConditionalObject conditional, bool canGib)
	{
		if (conditional != null && !((Object)(object)conditional.gameObject == (Object)null))
		{
			bool active = ConditionalShows(conditional, out var _);
			_ = conditional.gameObject.activeInHierarchy;
			conditional.SetActive(active);
		}
	}

	private bool ConditionalShows(ConditionalObject conditional, out bool failedHealth)
	{
		bool flag = true;
		failedHealth = false;
		if (conditional.restrictOnHealth)
		{
			flag = ((!Mathf.Approximately(conditional.healthRestrictionMin, conditional.healthRestrictionMax)) ? (healthFraction > conditional.healthRestrictionMin && healthFraction <= conditional.healthRestrictionMax) : Mathf.Approximately(healthFraction, conditional.healthRestrictionMin));
			failedHealth = !flag;
		}
		if (flag && IsOnAVehicle && conditional.restrictOnLockable)
		{
			flag = Vehicle.IsLockable == conditional.lockableRestriction;
		}
		if (flag && conditional.restrictOnAdjacent)
		{
			bool flag2 = false;
			bool flag3 = false;
			if (TryGetAdjacentModuleInFront(out var result))
			{
				flag2 = InSameVisualGroupAs(result, conditional.adjacentMatch);
			}
			if (TryGetAdjacentModuleBehind(out result))
			{
				flag3 = InSameVisualGroupAs(result, conditional.adjacentMatch);
			}
			switch (conditional.adjacentRestriction)
			{
			case ConditionalObject.AdjacentCondition.BothDifferent:
				flag = !flag2 && !flag3;
				break;
			case ConditionalObject.AdjacentCondition.SameInFront:
				flag = flag2;
				break;
			case ConditionalObject.AdjacentCondition.SameBehind:
				flag = flag3;
				break;
			case ConditionalObject.AdjacentCondition.DifferentInFront:
				flag = !flag2;
				break;
			case ConditionalObject.AdjacentCondition.DifferentBehind:
				flag = !flag3;
				break;
			case ConditionalObject.AdjacentCondition.BothSame:
				flag = flag2 & flag3;
				break;
			}
		}
		if (flag)
		{
			if (!IsOnAVehicle)
			{
				for (int i = 0; i < conditional.socketSettings.Length; i++)
				{
					flag = !conditional.socketSettings[i].HasSocketRestrictions;
					if (!flag)
					{
						break;
					}
				}
			}
			else
			{
				for (int j = 0; j < conditional.socketSettings.Length; j++)
				{
					ModularVehicleSocket socket = Vehicle.GetSocket(FirstSocketIndex + j);
					if (socket == null)
					{
						Debug.LogWarning((object)string.Format("{0} module got NULL socket at index {1}. Total vehicle sockets: {2} FirstSocketIndex: {3} Sockets taken: {4}", new object[5]
						{
							AssociatedItemDef.displayName.translated,
							FirstSocketIndex + j,
							Vehicle.TotalSockets,
							FirstSocketIndex,
							conditional.socketSettings.Length
						}));
					}
					flag = socket?.ShouldBeActive(conditional.socketSettings[j]) ?? false;
					if (!flag)
					{
						break;
					}
				}
			}
		}
		return flag;
	}

	public int ShownConditionals()
	{
		if (conditionalBits == null)
		{
			conditionalBits = ConditionalBits(conditionals);
		}
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < conditionalBits.Length; i++)
		{
			int num3 = conditionalBits[i];
			if (num3 >= 0 && (num2 & (1 << num3)) == 0)
			{
				num2 |= 1 << num3;
				if (ConditionalShows(conditionals[i], out var _))
				{
					num |= 1 << num3;
				}
			}
		}
		return num;
	}

	private static int[] ConditionalBits(List<ConditionalObject> list)
	{
		int[] array = new int[list?.Count ?? 0];
		int num = 0;
		for (int i = 0; i < array.Length; i++)
		{
			int j;
			for (j = 0; j < i && (list[i] == null || list[j] == null || !SameRule(list[i], list[j])); j++)
			{
			}
			ref int reference = ref array[i];
			int num2;
			if (list[i] == null)
			{
				num2 = -1;
			}
			else if (j < i)
			{
				num2 = array[j];
			}
			else
			{
				num2 = ((num < 30) ? num++ : (-1));
			}
			reference = num2;
		}
		return array;
	}

	private static bool SameRule(ConditionalObject a, ConditionalObject b)
	{
		int num = a.socketSettings?.Length ?? 0;
		if (a.restrictOnHealth != b.restrictOnHealth || (a.restrictOnHealth && (a.healthRestrictionMin != b.healthRestrictionMin || a.healthRestrictionMax != b.healthRestrictionMax)) || a.restrictOnLockable != b.restrictOnLockable || (a.restrictOnLockable && a.lockableRestriction != b.lockableRestriction) || a.restrictOnAdjacent != b.restrictOnAdjacent || (a.restrictOnAdjacent && (a.adjacentRestriction != b.adjacentRestriction || a.adjacentMatch != b.adjacentMatch)) || num != (b.socketSettings?.Length ?? 0))
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			ConditionalSocketSettings conditionalSocketSettings = a.socketSettings[i];
			ConditionalSocketSettings conditionalSocketSettings2 = b.socketSettings[i];
			if (conditionalSocketSettings.restrictOnLocation != conditionalSocketSettings2.restrictOnLocation || (conditionalSocketSettings.restrictOnLocation && conditionalSocketSettings.locationRestriction != conditionalSocketSettings2.locationRestriction) || conditionalSocketSettings.restrictOnWheel != conditionalSocketSettings2.restrictOnWheel || (conditionalSocketSettings.restrictOnWheel && conditionalSocketSettings.wheelRestriction != conditionalSocketSettings2.wheelRestriction))
			{
				return false;
			}
		}
		return true;
	}

	private bool TryGetAdjacentModuleInFront(out BaseVehicleModule result)
	{
		if (!IsOnAVehicle)
		{
			result = null;
			return false;
		}
		int socketIndex = FirstSocketIndex - 1;
		return Vehicle.TryGetModuleAt(socketIndex, out result);
	}

	private bool TryGetAdjacentModuleBehind(out BaseVehicleModule result)
	{
		if (!IsOnAVehicle)
		{
			result = null;
			return false;
		}
		int num = FirstSocketIndex + GetNumSocketsTaken() - 1;
		return Vehicle.TryGetModuleAt(num + 1, out result);
	}

	private bool InSameVisualGroupAs(BaseVehicleModule moduleEntity, ConditionalObject.AdjacentMatchType matchType)
	{
		if ((Object)(object)moduleEntity == (Object)null)
		{
			return false;
		}
		if (visualGroup == VisualGroup.None)
		{
			if (matchType == ConditionalObject.AdjacentMatchType.GroupNotExact)
			{
				return false;
			}
			return moduleEntity.prefabID == prefabID;
		}
		switch (matchType)
		{
		case ConditionalObject.AdjacentMatchType.GroupOrExact:
			if (moduleEntity.prefabID != prefabID)
			{
				return moduleEntity.visualGroup == visualGroup;
			}
			return true;
		case ConditionalObject.AdjacentMatchType.ExactOnly:
			return moduleEntity.prefabID == prefabID;
		case ConditionalObject.AdjacentMatchType.GroupNotExact:
			if (moduleEntity.prefabID != prefabID)
			{
				return moduleEntity.visualGroup == visualGroup;
			}
			return false;
		default:
			return false;
		}
	}

	protected bool CanBeUsedNowBy(BasePlayer player)
	{
		if (!IsOnAVehicle || (Object)(object)player == (Object)null)
		{
			return false;
		}
		if (Vehicle.IsEditableNow || Vehicle.IsDead() || !Vehicle.PlayerIsMounted(player))
		{
			return false;
		}
		return Vehicle.PlayerCanUseThis(player, ModularCarCodeLock.LockType.General);
	}

	public bool PlayerIsLookingAtUsable(string lookingAtColldierName, string usableColliderName)
	{
		return string.Compare(lookingAtColldierName, usableColliderName, ignoreCase: true) == 0;
	}

	public override void Load(LoadInfo info)
	{
		base.Load(info);
	}

	public override bool IsVehicleRoot()
	{
		return false;
	}
}
