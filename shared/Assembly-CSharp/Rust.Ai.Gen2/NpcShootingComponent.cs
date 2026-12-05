using System;
using ConVar;
using UnityEngine;

namespace Rust.Ai.Gen2;

[SoftRequireComponent(typeof(SenseComponent))]
public class NpcShootingComponent : EntityComponent<BaseEntity>
{
	[Header("Weapon Stats")]
	[SerializeField]
	public ItemDefinition weaponItemDefinition;

	[SerializeField]
	private Vector3 offset = new Vector3(0.25f, 1.4f, 0.71f);

	[SerializeField]
	private float damageModifier = 1f;

	[SerializeField]
	private float closeRangeHitChance = 0.73f;

	[SerializeField]
	private float midRangeHitChance = 0.51f;

	[SerializeField]
	private float longRangeHitChance = 0.43f;

	private const float spreadWhenAccurate = 0.1f;

	private AttackEntity weapon;

	private SenseComponent _senses;

	private RustNavMeshAgent _agent;

	private double burstEndTime;

	private double nextBurstBeginTime;

	private bool toggleAttachmentLightAtNight;

	private SenseComponent Senses => _senses ?? (_senses = ((Component)this).GetComponent<SenseComponent>());

	private NpcRandom Rng => NpcRandom.Of(baseEntity);

	private RustNavMeshAgent Agent => _agent ?? (_agent = ((Component)this).GetComponent<RustNavMeshAgent>());

	private Vector3 EyePosition
	{
		get
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return Senses.EyePosition;
		}
	}

	public bool AllowShooting { get; set; } = true;

	public bool AllowBeingAccurate { get; set; } = true;

	public bool OnlyShootIfTargetIsVisible { get; set; } = true;

	public override void ServerInitPostNetworkGroupAssign()
	{
		base.ServerInitPostNetworkGroupAssign();
		Item item = ItemManager.Create(weaponItemDefinition, 1, 0uL, isServerSide: true, 0uL);
		HeldEntity component = ((Component)item.GetHeldEntity()).GetComponent<HeldEntity>();
		weapon = component as AttackEntity;
		weapon.limitNetworking = false;
		weapon.SetHeld(bHeld: true);
		weapon.SetParent(baseEntity, StringPool.Get(weapon.handBone));
		weapon.TopUpAmmo();
		if (BaseNetworkableEx.Is<BaseProjectile>((Object)(object)weapon, out BaseProjectile _) && item.contents != null)
		{
			Item item2 = ItemManager.CreateByName((toggleAttachmentLightAtNight = Rng.Range(0, 3) == 0) ? "weapon.mod.flashlight" : "weapon.mod.lasersight", 1, 0uL);
			if (!item2.MoveToContainer(item.contents))
			{
				item2.Remove();
			}
			else if (!toggleAttachmentLightAtNight)
			{
				weapon.SetLightsOn(isOn: true);
			}
		}
		weapon.EnableSaving(baseEntity.enableSaving);
		foreach (BaseEntity child in weapon.children)
		{
			child.EnableSaving(baseEntity.enableSaving);
		}
	}

	public override void DestroyShared()
	{
		base.DestroyShared();
		if ((Object)(object)weapon != (Object)null && !weapon.IsDestroyed)
		{
			if (AI.logIssues && (Object)(object)weapon.GetParentEntity() != (Object)(object)baseEntity)
			{
				Debug.LogError((object)$"Weapon {weapon} of {baseEntity} was not parented to the entity.", (Object)(object)weapon);
			}
			weapon.Kill();
			weapon = null;
		}
	}

	private void Reset()
	{
		burstEndTime = 0.0;
		nextBurstBeginTime = 0.0;
	}

	private void Update()
	{
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_028b: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0294: Unknown result type (might be due to invalid IL or missing references)
		//IL_0299: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0271: Unknown result type (might be due to invalid IL or missing references)
		//IL_0275: Unknown result type (might be due to invalid IL or missing references)
		//IL_0281: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_030c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0311: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0368: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		if (!baseEntity.isServer)
		{
			return;
		}
		if ((Object)(object)weapon.GetParentEntity() != (Object)(object)baseEntity && AI.logIssues)
		{
			Debug.LogError((object)$"Weapon {weapon} of {baseEntity} was not parented to the entity.", (Object)(object)weapon);
		}
		if ((BaseNetworkableEx.Is<BaseCombatEntity>((Object)(object)baseEntity, out BaseCombatEntity castedUnityObject) && castedUnityObject.IsDead()) || IsReloading())
		{
			return;
		}
		if (toggleAttachmentLightAtNight)
		{
			if (TOD_Sky.Instance.IsNight && !weapon.LightsOn())
			{
				weapon.SetLightsOn(isOn: true);
			}
			else if (TOD_Sky.Instance.IsDay && weapon.LightsOn())
			{
				weapon.SetLightsOn(isOn: false);
			}
		}
		if (!Senses.FindTarget(out var target))
		{
			Reset();
			if (ShouldReload(weapon, 0.5f))
			{
				Reload();
			}
		}
		else
		{
			if (!Senses.GetVisibilityStatus(target, out var status))
			{
				return;
			}
			if (ShouldReload(weapon, 0.5f) && !status.IsAware && status.timeNotVisible > 6f)
			{
				Reload();
			}
			else
			{
				if (!AllowShooting || Agent.IsFasterThan(RustNavMeshAgent.Speeds.Jog) || weapon.HasAttackCooldown())
				{
					return;
				}
				double timeAsDouble = Time.timeAsDouble;
				if ((timeAsDouble > burstEndTime && timeAsDouble < nextBurstBeginTime) || !Senses.FindLKP(target, out var lkp))
				{
					return;
				}
				bool flag = status.IsVisible && status.IsAware;
				bool flag2 = !OnlyShootIfTargetIsVisible && status.timeNotVisible <= 5f;
				if ((!flag && !flag2) || Vector3.Angle(((Component)baseEntity).transform.forward, Vector3Ex.WithY(lkp - ((Component)baseEntity).transform.position, 0f)) > 5f)
				{
					return;
				}
				Vector3 entityPointToShootAt = GetEntityPointToShootAt(target, lkp);
				Vector3 val = entityPointToShootAt;
				float num = Mathx.RemapValClamped(Vector3.Distance(((Component)baseEntity).transform.position, lkp), 0f, weapon.effectiveRange, 0f, 1f);
				bool flag3 = false;
				if (flag)
				{
					float num2 = 0.1f;
					float num3 = 0.1f;
					flag3 = CheckIfShouldMiss(target, num, lkp);
					if (flag3)
					{
						Vector3 extents = target.bounds.extents;
						num2 += extents.x;
						num3 += extents.y;
					}
					val += CalculateSpreadOffset(entityPointToShootAt, num2, num3);
				}
				else
				{
					val += CalculateSpreadOffset(entityPointToShootAt);
				}
				Vector3 muzzleEstimatedPositionOnServer = GetMuzzleEstimatedPositionOnServer(lkp);
				if (!flag3 && !CanShootFromAt(muzzleEstimatedPositionOnServer, val))
				{
					if (!Senses.FindLKP(target, out var lkp2, applyHeightOffset: true, predict: false, ignoreCrouch: false))
					{
						return;
					}
					val = lkp2;
				}
				Matrix4x4 value = Matrix4x4.TRS(muzzleEstimatedPositionOnServer, Quaternion.LookRotation(val - muzzleEstimatedPositionOnServer), Vector3.one);
				weapon.ServerUse(new HeldEntityServerUseParams(damageModifier, 1f, value, useBulletThickness: false, useProtectionForNPCs: true));
				baseEntity.ClientRPC(RpcTarget.NetworkGroup("CL_Attack"));
				if (status.IsAware && status.IsVisible)
				{
					SingletonComponent<NpcNoiseManager>.Instance.OnNpcWeaponShot(baseEntity, target, val);
				}
				if (ShouldReload(weapon))
				{
					Reset();
					Reload();
				}
				if (timeAsDouble >= nextBurstBeginTime)
				{
					if (num < 0.5f)
					{
						burstEndTime = timeAsDouble + (double)((float)Rng.Range(3, 10) * weapon.repeatDelay);
						nextBurstBeginTime = burstEndTime + (double)Rng.Range(0.3f, 0.4f);
					}
					else if (num < 1f)
					{
						burstEndTime = timeAsDouble + (double)((float)Rng.Range(3, 6) * weapon.repeatDelay);
						nextBurstBeginTime = burstEndTime + (double)Rng.Range(0.5f, 1.2f);
					}
					else
					{
						burstEndTime = timeAsDouble + (double)(3f * weapon.repeatDelay);
						nextBurstBeginTime = burstEndTime + (double)Rng.Range(0.5f, 1.5f);
					}
				}
			}
		}
	}

	private bool CheckIfShouldMiss(BaseEntity target, float distanceRatio, Vector3 groundLkp)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (!AllowBeingAccurate)
		{
			return true;
		}
		target.ToNonNpcPlayer(out var player);
		float num;
		if ((Object)(object)player != (Object)null && ((player.IsRunning() && Vector3.Angle(player.estimatedVelocity, ((Component)baseEntity).transform.position - groundLkp) < 30f) || player.estimatedSpeed < 1f))
		{
			num = 1f;
		}
		else if ((Object)(object)player != (Object)null && player.IsRunning())
		{
			num = 0.5f;
		}
		else if (distanceRatio < 0.5f)
		{
			num = 1f;
		}
		else
		{
			num = ((!(distanceRatio < 1f)) ? 0.5f : 0.75f);
		}
		num *= ((distanceRatio < 0.5f) ? closeRangeHitChance : ((distanceRatio < 1f) ? midRangeHitChance : longRangeHitChance));
		return Rng.Value > num;
	}

	public bool CanShootFromAt(Vector3 potentialLocation, Vector3 targetLocation, string debugCategory = "shoot trace")
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		return !Senses.IsLineOccluded(potentialLocation, targetLocation, 1218519297, debugCategory);
	}

	public bool IsReloading()
	{
		if ((Object)(object)weapon == (Object)null)
		{
			return false;
		}
		return weapon.ServerIsReloading();
	}

	private static bool ShouldReload(AttackEntity weapon, float ammoThresholdModifier = 0f)
	{
		if ((Object)(object)weapon == (Object)null)
		{
			return false;
		}
		int ammoCount = GetAmmoCount(weapon);
		if (Mathf.Approximately(ammoThresholdModifier, 0f))
		{
			return ammoCount <= 0;
		}
		int num = Mathf.FloorToInt((float)GetMagazineSize(weapon) * ammoThresholdModifier);
		return ammoCount <= num;
	}

	private static int GetAmmoCount(AttackEntity weapon)
	{
		if ((Object)(object)weapon == (Object)null)
		{
			return 0;
		}
		if (BaseNetworkableEx.Is<BaseProjectile>((Object)(object)weapon, out BaseProjectile castedUnityObject))
		{
			return castedUnityObject.primaryMagazine.contents;
		}
		if (BaseNetworkableEx.Is<FlameThrower>((Object)(object)weapon, out FlameThrower castedUnityObject2))
		{
			return castedUnityObject2.ammo;
		}
		return 0;
	}

	private static int GetMagazineSize(AttackEntity weapon)
	{
		if ((Object)(object)weapon == (Object)null)
		{
			return 0;
		}
		if (BaseNetworkableEx.Is<BaseProjectile>((Object)(object)weapon, out BaseProjectile castedUnityObject))
		{
			return castedUnityObject.primaryMagazine.definition.builtInSize;
		}
		if (BaseNetworkableEx.Is<FlameThrower>((Object)(object)weapon, out FlameThrower castedUnityObject2))
		{
			return castedUnityObject2.maxAmmo;
		}
		return 0;
	}

	private void Reload()
	{
		weapon.ServerReload();
		baseEntity.ClientRPC(RpcTarget.NetworkGroup("CL_Reload"));
	}

	private Vector3 CalculateSpreadOffset(Vector3 targetPos, float spreadX = 0.1f, float spreadY = 0.1f)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		Vector3 val = targetPos - EyePosition;
		Vector3 normalized = val.normalized;
		Vector3 val2 = Vector3.up;
		if (Mathf.Abs(Vector3.Dot(normalized, Vector3.up)) > 0.99f)
		{
			val2 = Vector3.right;
		}
		val = Vector3.Cross(normalized, val2);
		Vector3 normalized2 = val.normalized;
		val = Vector3.Cross(normalized2, normalized);
		Vector3 normalized3 = val.normalized;
		float num = Rng.Range(0f, MathF.PI * 2f);
		return normalized2 * Mathf.Cos(num) * spreadX + normalized3 * Mathf.Sin(num) * spreadY;
	}

	public static Vector3 GetEntityPointToShootAt(BaseEntity entity, Vector3 entityGroundPos)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		return entityGroundPos + entity.bounds.extents.y * Vector3.up;
	}

	public Vector3 GetMuzzleEstimatedPositionOnServer(Vector3 targetGroundPos, bool noZ = false)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		Quaternion val = Quaternion.LookRotation(targetGroundPos - ((Component)baseEntity).transform.position);
		if (noZ)
		{
			return ((Component)baseEntity).transform.TransformPoint(Vector3Ex.WithZ(offset, 0f));
		}
		Quaternion val2 = Quaternion.Inverse(((Component)baseEntity).transform.rotation) * val;
		return ((Component)baseEntity).transform.TransformPoint(val2 * Vector3Ex.WithXY(offset, 0f, 0f) + Vector3Ex.WithZ(offset, 0f));
	}

	public NpcShootingComponent()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
	}
}
