using System;
using System.Collections.Generic;
using System.IO;
using Facepunch;
using Network;
using Network.Visibility;
using ProtoBuf;
using SilentOrbit.ProtocolBuffers;
using UnityEngine;

public static class EffectNetwork
{
	public static void Send(Effect effect, EntityNetworkRange networkRange = EntityNetworkRange.Medium)
	{
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		if (Net.sv == null || !Net.sv.IsConnected())
		{
			return;
		}
		using (TimeWarning.New("EffectNetwork.Send"))
		{
			if (!string.IsNullOrEmpty(effect.pooledString))
			{
				((EffectData)effect).pooledstringid = StringPool.Get(effect.pooledString);
			}
			if (((EffectData)effect).pooledstringid == 0)
			{
				Debug.Log((object)("String ID is 0 - unknown effect " + effect.pooledString));
				return;
			}
			List<Connection> list;
			if (effect.broadcast)
			{
				list = BaseNetworkable.GlobalNetworkGroup.subscribers;
			}
			else if (effect.targets != null)
			{
				list = effect.targets;
			}
			else
			{
				Group obj;
				if (((EffectData)effect).entity.IsValid)
				{
					BaseEntity baseEntity = BaseNetworkable.serverEntities.Find(((EffectData)effect).entity) as BaseEntity;
					if (!baseEntity.IsValid())
					{
						return;
					}
					obj = baseEntity.net.group;
					if (RoomNetworkGroups.IsRoomGroup(obj))
					{
						SendOutsideRoom(effect, baseEntity, obj);
					}
				}
				else
				{
					obj = Net.sv.visibility.GetGroup(effect.worldPos, networkRange);
				}
				if (obj == null)
				{
					return;
				}
				list = obj.subscribers;
			}
			if (list != null)
			{
				SendEffect(effect, list);
			}
		}
	}

	private static void SendEffect(Effect effect, List<Connection> recipients)
	{
		if ((Object)(object)effect.invisibleInstigator != (Object)null)
		{
			SendEffectFromInvisibleInstigator(effect, recipients, effect.invisibleInstigator);
		}
		else
		{
			SendEffectToRecipients(effect, recipients);
		}
	}

	private static void SendOutsideRoom(Effect effect, BaseEntity entity, Group roomGroup)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		PooledList<Connection> val = Pool.Get<PooledList<Connection>>();
		try
		{
			GetListenersOutsideRoom(entity, roomGroup, (List<Connection>)(object)val);
			if (((List<Connection>)(object)val).Count != 0)
			{
				NetworkableId entity2 = ((EffectData)effect).entity;
				uint bone = ((EffectData)effect).bone;
				Vector3 origin = ((EffectData)effect).origin;
				Vector3 normal = ((EffectData)effect).normal;
				DetachFromEntity(effect, entity);
				SendEffect(effect, (List<Connection>)(object)val);
				((EffectData)effect).entity = entity2;
				((EffectData)effect).bone = bone;
				((EffectData)effect).origin = origin;
				((EffectData)effect).normal = normal;
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public static void GetListenersOutsideRoom(BaseEntity entity, Group roomGroup, List<Connection> listeners)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		Group obj = Net.sv.visibility.GetGroup(((Component)entity).transform.position, entity.networkRange);
		if (obj?.subscribers == null)
		{
			return;
		}
		foreach (Connection subscriber in obj.subscribers)
		{
			if (roomGroup.subscribers == null || !roomGroup.subscribers.Contains(subscriber))
			{
				listeners.Add(subscriber);
			}
		}
	}

	public static void DetachFromEntity(Effect effect, BaseEntity entity)
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		if (((EffectData)effect).bone != StringPool.closest)
		{
			Transform val = ((((EffectData)effect).bone == 0) ? null : entity.FindBone(StringPool.Get(((EffectData)effect).bone)));
			Matrix4x4 localToWorldMatrix = (((Object)(object)val != (Object)null) ? val : ((Component)entity).transform).localToWorldMatrix;
			((EffectData)effect).origin = localToWorldMatrix.MultiplyPoint(((EffectData)effect).origin);
			((EffectData)effect).normal = localToWorldMatrix.MultiplyVector(((EffectData)effect).normal);
		}
		((EffectData)effect).entity = default;
		((EffectData)effect).bone = 0u;
	}

	private static void SendEffectToRecipients(Effect effect, List<Connection> recipients)
	{
		NetWrite netWrite = Net.sv.StartWrite();
		netWrite.PacketID(Message.Type.Effect);
		ProtoStreamExtensions.WriteToStream((IProto)(object)effect, (Stream)netWrite, false, 2097152);
		NetProfileCapture.Annotate(netWrite, ((EffectData)effect).entity.Value, 0u, ((EffectData)effect).pooledstringid, auxIsStringId: true);
		netWrite.Send(new SendInfo(recipients));
	}

	private static bool IsAttachedToInvisiblePlayer(Effect effect)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		return BaseNetworkable.serverEntities.Find(((EffectData)effect).entity)?.shouldFilterSubscribers ?? false;
	}

	private static void SendEffectFromInvisibleInstigator(Effect effect, List<Connection> recipients, BasePlayer instigator)
	{
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		PooledList<Connection> val = Pool.Get<PooledList<Connection>>();
		try
		{
			PooledList<Connection> val2 = Pool.Get<PooledList<Connection>>();
			try
			{
				foreach (Connection recipient in recipients)
				{
					if (recipient.player is BasePlayer player && instigator.ShouldNetworkToSkipOcclusion(player))
					{
						((List<Connection>)(object)val).Add(recipient);
					}
					else
					{
						((List<Connection>)(object)val2).Add(recipient);
					}
				}
				if (((List<Connection>)(object)val).Count > 0)
				{
					SendEffectToRecipients(effect, (List<Connection>)(object)val);
				}
				if (((List<Connection>)(object)val2).Count != 0 && !IsAttachedToInvisiblePlayer(effect))
				{
					ulong source = ((EffectData)effect).source;
					NetworkableId sourceEntity = ((EffectData)effect).sourceEntity;
					if (BaseNetworkable.serverEntities.Find(sourceEntity) is HeldEntity heldEntity)
					{
						((EffectData)effect).invisiblePlayerData = Pool.Get<InvisiblePlayerEffectData>();
						((EffectData)effect).invisiblePlayerData.heldEntityPrefabID = heldEntity.prefabID;
						((EffectData)effect).invisiblePlayerData.heldItemID = heldEntity.GetItem()?.info.itemid ?? 0;
					}
					((EffectData)effect).source = 0uL;
					((EffectData)effect).sourceEntity = default;
					SendEffectToRecipients(effect, (List<Connection>)(object)val2);
					((EffectData)effect).source = source;
					((EffectData)effect).sourceEntity = sourceEntity;
					if (((EffectData)effect).invisiblePlayerData != null)
					{
						((EffectData)effect).invisiblePlayerData.ResetToPool();
						((EffectData)effect).invisiblePlayerData = null;
					}
				}
			}
			finally
			{
				((IDisposable)val2)?.Dispose();
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public static void Send(Effect effect, Connection target)
	{
		((EffectData)effect).pooledstringid = StringPool.Get(effect.pooledString);
		if (((EffectData)effect).pooledstringid == 0)
		{
			Debug.LogWarning((object)("EffectNetwork.Send - unpooled effect name: " + effect.pooledString));
			return;
		}
		NetWrite netWrite = Net.sv.StartWrite();
		netWrite.PacketID(Message.Type.Effect);
		ProtoStreamExtensions.WriteToStream((IProto)(object)effect, (Stream)netWrite, false, 2097152);
		NetProfileCapture.Annotate(netWrite, ((EffectData)effect).entity.Value, 0u, ((EffectData)effect).pooledstringid, auxIsStringId: true);
		netWrite.Send(new SendInfo(target));
	}
}
