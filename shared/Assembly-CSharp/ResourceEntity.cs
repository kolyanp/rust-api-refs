using System;
using Facepunch;
using Oxide.Core;
using ProtoBuf;
using UnityEngine;
using UnityEngine.Serialization;

public class ResourceEntity : BaseEntity
{
	[FormerlySerializedAs("health")]
	public float startHealth;

	[FormerlySerializedAs("protection")]
	public ProtectionProperties baseProtection;

	public float health;

	public bool skipDecorComponents;

	protected ResourceDispenser resourceDispenser;

	private const float MinHeightAboveTerrain = 0.1f;

	[NonSerialized]
	protected bool isKilled;

	public override void Load(LoadInfo info)
	{
		base.Load(info);
		if (info.msg.resource != null)
		{
			health = info.msg.resource.health;
		}
	}

	public override void InitShared()
	{
		base.InitShared();
		if (isServer && !skipDecorComponents)
		{
			DecorComponent[] components = PrefabAttribute.server.FindAll<DecorComponent>(prefabID);
			((Component)this).transform.ApplyDecorComponentsScaleOnly(components);
		}
	}

	public override void ServerInit()
	{
		base.ServerInit();
		resourceDispenser = ((Component)this).GetComponent<ResourceDispenser>();
		if (health == 0f)
		{
			health = startHealth;
		}
	}

	public override void Save(SaveInfo info)
	{
		base.Save(info);
		if (info.forDisk)
		{
			info.msg.resource = Pool.Get<BaseResource>();
			info.msg.resource.health = Health();
		}
	}

	public override float MaxHealth()
	{
		return startHealth;
	}

	public override float Health()
	{
		return health;
	}

	protected virtual void OnHealthChanged()
	{
	}

	public static bool IsAboveTerrain(Vector3 worldPos)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)TerrainMeta.HeightMap == (Object)null))
		{
			return worldPos.y >= TerrainMeta.HeightMap.GetHeight(worldPos) + 0.1f;
		}
		return true;
	}

	public override void OnAttacked(HitInfo info)
	{
		if (!isServer || isKilled || Interface.CallHook("OnEntityTakeDamage", this, info) != null)
		{
			return;
		}
		if ((Object)(object)resourceDispenser != (Object)null)
		{
			resourceDispenser.OnResourceDispenserAttacked(info);
		}
		if (!info.DidGather)
		{
			if (Object.op_Implicit((Object)(object)baseProtection))
			{
				baseProtection.Scale(info.damageTypes);
			}
			float num = info.damageTypes.Total();
			health -= num;
			if (health <= 0f)
			{
				OnDied(info);
			}
			else
			{
				OnHealthChanged();
			}
		}
	}

	public virtual void OnDied(HitInfo info)
	{
		isKilled = true;
		Interface.CallHook("OnEntityDeath", this, info);
		Kill();
	}

	public override float AntiHackPadding()
	{
		return 1f;
	}
}
