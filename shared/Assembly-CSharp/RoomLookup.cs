using System;
using System.Collections.Generic;
using Development.Attributes;
using Facepunch;
using UnityEngine;

[ResetStaticFields]
public class RoomLookup
{
	private struct CachedRoom
	{
		public Room Room;

		public int Generation;

		public Vector3 Position;

		public int Regions;

		public Room[] Spanned;

		public int[] SpannedGenerations;
	}

	private struct CachedPlayerRoom
	{
		public Room Room;

		public int Generation;

		public int PartitionVersion;

		public int Regions;

		public Vector3 Position;
	}

	private static ListHashSet<BaseEntity> doorwayHosts = new ListHashSet<BaseEntity>();

	private static Dictionary<BaseEntity, CachedRoom> deployableRooms = new Dictionary<BaseEntity, CachedRoom>();

	private static Dictionary<BasePlayer, CachedPlayerRoom> playerRooms = new Dictionary<BasePlayer, CachedPlayerRoom>();

	private const float PlayerRoomRecheckDistance = 0.5f;

	public const float RoomProbeRadius = 4f;

	private const float RoomProbeFallbackRadius = 8f;

	private const float RoomProbeMargin = 3f;

	private const float NearProbeRadius = 2f;

	private const float OpeningReach = 1.4f;

	private const float NearProbeAccept = 1.2f;

	private static readonly List<BaseEntity> probeEntities = new List<BaseEntity>();

	private static readonly List<BlockFace> probeFaces = new List<BlockFace>();

	private const float FaceOverhang = 0.5f;

	private static readonly ListHashSet<Room> probeRooms = new ListHashSet<Room>();

	private static List<Bounds> changedRegions = new List<Bounds>();

	private static int regionsBase;

	private const int MaxChangedRegions = 1024;

	private const float RegionReach = 7f;

	private static int RegionCount => regionsBase + changedRegions.Count;

	public static bool RegisterBlock(BaseEntity entity)
	{
		if (entity.faces == null)
		{
			return false;
		}
		bool flag = PrefabAttribute.server.Find<RoomDoorwayDefinition>(entity.prefabID) != null || IsSeeThrough(entity);
		if (!flag)
		{
			foreach (BlockFace face in entity.faces)
			{
				if (!face.SealsRoom)
				{
					flag = true;
					break;
				}
			}
		}
		if (flag)
		{
			doorwayHosts.TryAdd(entity);
		}
		return flag;
	}

	public static void UnregisterBlock(BaseEntity entity)
	{
		doorwayHosts.Remove(entity);
	}

	public static void Clear()
	{
		doorwayHosts.Clear();
		ForgetRooms();
	}

	public static bool IsVisionBlockingDoor(BaseEntity entity)
	{
		if ((Object)(object)entity != (Object)null)
		{
			return PrefabAttribute.server.Find<RoomVisionBlocker>(entity.prefabID) != null;
		}
		return false;
	}

	public static bool IsRoomDoor(BaseEntity entity)
	{
		return (Object)(object)FindDoorwayHost(entity) != (Object)null;
	}

	public static BaseEntity FindDoorwayHost(BaseEntity entity)
	{
		List<EntityLink> entityLinks = entity.GetEntityLinks(linkToNeighbours: false);
		for (int i = 0; i < entityLinks.Count; i++)
		{
			ReadOnlySpan<EntityLink> connections = entityLinks[i].connections;
			for (int j = 0; j < connections.Length; j++)
			{
				EntityLink entityLink = connections[j];
				BaseEntity owner = entityLink.owner;
				if ((Object)(object)owner == (Object)null || owner.IsDestroyed)
				{
					continue;
				}
				RoomDoorwayDefinition roomDoorwayDefinition = PrefabAttribute.server.Find<RoomDoorwayDefinition>(owner.prefabID);
				if (roomDoorwayDefinition?.DoorSocketNames == null)
				{
					continue;
				}
				string[] doorSocketNames = roomDoorwayDefinition.DoorSocketNames;
				foreach (string value in doorSocketNames)
				{
					if (entityLink.socket.socketName.Contains(value))
					{
						return owner;
					}
				}
			}
		}
		return null;
	}

	public static bool AddDoorways(BaseEntity host)
	{
		bool permanentlyOpen = PrefabAttribute.server.Find<RoomDoorwayDefinition>(host.prefabID) == null || IsSeeThrough(host);
		return RoomDoorwayBuilder.AddHost(host.faces, permanentlyOpen);
	}

	private static bool IsSeeThrough(BaseEntity entity)
	{
		if (entity is BuildingBlock buildingBlock)
		{
			return !buildingBlock.SkinBlocksVision();
		}
		return false;
	}

	public static void CreateAllDoorways()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BaseEntity> enumerator = doorwayHosts.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				BaseEntity current = enumerator.Current;
				if (!((Object)(object)current == (Object)null) && !current.IsDestroyed && current.faces != null)
				{
					AddDoorways(current);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		RefreshDoors();
	}

	public static void ReleaseAllDoorways()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BaseEntity> enumerator = doorwayHosts.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				BaseEntity current = enumerator.Current;
				if ((Object)(object)current != (Object)null && current.faces != null)
				{
					RoomDoorwayBuilder.RemoveHost(current.faces);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
	}

	private static void RefreshDoors()
	{
		for (int num = doorwayHosts.Count - 1; num >= 0; num--)
		{
			BaseEntity baseEntity = doorwayHosts[num];
			if ((Object)(object)baseEntity == (Object)null || baseEntity.IsDestroyed || baseEntity.faces == null)
			{
				doorwayHosts.RemoveAt(num);
			}
			else
			{
				RefreshDoor(baseEntity);
			}
		}
	}

	public static void RefreshDoors(ListHashSet<BaseEntity> hosts)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BaseEntity> enumerator = hosts.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				BaseEntity current = enumerator.Current;
				if (!((Object)(object)current == (Object)null) && !current.IsDestroyed && current.faces != null)
				{
					RefreshDoor(current);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
	}

	private static void RefreshDoor(BaseEntity host)
	{
		RoomDoorwayDefinition roomDoorwayDefinition = PrefabAttribute.server.Find<RoomDoorwayDefinition>(host.prefabID);
		if (!(roomDoorwayDefinition == null))
		{
			BaseEntity door = FindDoor(host, roomDoorwayDefinition, out var visionBlocker);
			RoomDoorwayBuilder.SetDoor(host.faces, door, visionBlocker);
		}
	}

	public static Room GetRoomForDeployable(BaseEntity deployable)
	{
		return Resolve(deployable).Room;
	}

	public static void GetRoomsForDeployable(BaseEntity deployable, List<Room> into)
	{
		CachedRoom cachedRoom = Resolve(deployable);
		if (cachedRoom.Room == null)
		{
			return;
		}
		into.Add(cachedRoom.Room);
		if (cachedRoom.Spanned == null)
		{
			return;
		}
		Room[] spanned = cachedRoom.Spanned;
		foreach (Room room in spanned)
		{
			if (room != null && !into.Contains(room))
			{
				into.Add(room);
			}
		}
	}

	private static CachedRoom Resolve(BaseEntity deployable)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		if (deployableRooms.TryGetValue(deployable, out var value) && IsCacheLive(in value))
		{
			if (value.Regions != RegionCount)
			{
				value.Regions = RegionCount;
				deployableRooms[deployable] = value;
			}
			return value;
		}
		Vector3 position = ProbePosition(deployable);
		Room room = ResolveRoomNear(position);
		value = new CachedRoom
		{
			Room = room,
			Generation = (room?.Generation ?? 0),
			Position = position,
			Regions = RegionCount
		};
		if (room != null)
		{
			CaptureSpannedRooms(deployable, room, ref value);
		}
		deployableRooms[deployable] = value;
		return value;
	}

	private static bool IsCacheLive(in CachedRoom cached)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		if (ChangedNear(cached.Position, cached.Regions))
		{
			return false;
		}
		if (!IsRoomLive(cached.Room, cached.Generation))
		{
			return false;
		}
		if (cached.Spanned != null)
		{
			for (int i = 0; i < cached.Spanned.Length; i++)
			{
				if (!IsRoomLive(cached.Spanned[i], cached.SpannedGenerations[i]))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool IsRoomLive(Room room, int generation)
	{
		if (room != null)
		{
			if (room.Generation == generation)
			{
				return room.Faces.Count > 0;
			}
			return false;
		}
		return true;
	}

	private static void CaptureSpannedRooms(BaseEntity deployable, Room room, ref CachedRoom cached)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		List<Room> list = Pool.Get<List<Room>>();
		try
		{
			OBB bounds = deployable.WorldSpaceBounds();
			GatherSpannableFaces(bounds, probeFaces);
			AddSpannedRooms(room, bounds, probeFaces, list);
			if (list.Count != 0)
			{
				cached.Spanned = list.ToArray();
				cached.SpannedGenerations = new int[list.Count];
				for (int i = 0; i < list.Count; i++)
				{
					cached.SpannedGenerations[i] = list[i].Generation;
				}
				RoomNetworkGroups.SpanningDeployables++;
			}
		}
		finally
		{
			Pool.FreeUnmanaged<Room>(ref list);
		}
	}

	public static void GatherSpannableFaces(OBB bounds, List<BlockFace> into)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		GatherFaces(bounds.position, bounds.extents.magnitude + 0.1f + 1.4f, into);
	}

	public static void AddSpannedRooms(Room room, OBB bounds, List<BlockFace> faces, List<Room> into)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		foreach (BlockFace face in faces)
		{
			Room room2 = face.Room;
			if (room2 != null && room2 != room && !into.Contains(room2) && face.Spans(bounds))
			{
				into.Add(room2);
			}
		}
	}

	public static void ForgetEntity(BaseEntity entity)
	{
		if (deployableRooms.Count > 0)
		{
			deployableRooms.Remove(entity);
		}
		if (playerRooms.Count > 0 && entity is BasePlayer key)
		{
			playerRooms.Remove(key);
		}
	}

	public static Room GetRoomForPlayer(BasePlayer player)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		Vector3 position = ((Component)player).transform.position;
		if (playerRooms.TryGetValue(player, out var value) && (value.Room == null || (value.Room.Generation == value.Generation && value.Room.Faces.Count > 0)))
		{
			Vector3 val = value.Position - position;
			if (val.sqrMagnitude < 0.25f)
			{
				if (value.PartitionVersion == RoomOcclusionManager.PartitionVersion)
				{
					return value.Room;
				}
				if (value.Position == position && !ChangedNear(ProbePosition(player), value.Regions))
				{
					value.PartitionVersion = RoomOcclusionManager.PartitionVersion;
					value.Regions = RegionCount;
					playerRooms[player] = value;
					return value.Room;
				}
			}
		}
		Room room = ResolveRoomNear((BaseEntity)player, 4f);
		playerRooms[player] = new CachedPlayerRoom
		{
			Room = room,
			Generation = (room?.Generation ?? 0),
			PartitionVersion = RoomOcclusionManager.PartitionVersion,
			Regions = RegionCount,
			Position = position
		};
		return room;
	}

	public static Room GetRoomForCamera(BaseEntity camera)
	{
		return ResolveRoomNear(camera);
	}

	public static Room ResolveRoomAt(Vector3 position, List<BlockFace> candidates)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		float nearestDistance;
		return ResolveRoomAt(position, candidates, out nearestDistance);
	}

	public static Room ResolveRoomAt(Vector3 position, List<BlockFace> candidates, out float nearestDistance)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		Room result = null;
		float num = float.MaxValue;
		foreach (BlockFace candidate in candidates)
		{
			if (candidate.Room != null && !(Vector3.Dot(position - candidate.WorldCenter, candidate.WorldNormal) <= 0f))
			{
				float num2 = candidate.SqrDistance(position, out var sqrOverhang);
				if (!(sqrOverhang > 0.25f) && !(num2 >= num))
				{
					num = num2;
					result = candidate.Room;
				}
			}
		}
		nearestDistance = Mathf.Sqrt(num);
		return result;
	}

	private static Vector3 ProbePosition(BaseEntity entity)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		return ((Component)entity).transform.TransformPoint(entity.bounds.center);
	}

	private static Room ResolveRoomNear(BaseEntity entity, float radius = 4f)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		return ResolveRoomNear(ProbePosition(entity), radius);
	}

	private static Room ResolveRoomNear(Vector3 position, float radius = 4f)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		if (!RoomOcclusionManager.RoomIndex.AnyNear(position, radius + 3f))
		{
			return null;
		}
		GatherFaces(position, 2f, probeFaces);
		Room room = ResolveRoomAt(position, probeFaces, out var nearestDistance);
		if (room != null && nearestDistance <= 1.2f)
		{
			return room;
		}
		GatherFaces(position, radius, probeFaces);
		room = ResolveRoomAt(position, probeFaces);
		if (room == null && radius < 8f && InsideEnclosedRoomBounds(position))
		{
			room = ResolveRoomNear(position, 8f);
			if (room != null && !room.Bounds.Contains(position))
			{
				room = null;
			}
		}
		return room;
	}

	private static bool InsideEnclosedRoomBounds(Vector3 position)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		probeRooms.Clear();
		RoomOcclusionManager.RoomIndex.Gather(position, 0.01f, probeRooms);
		Enumerator<Room> enumerator = probeRooms.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Room current = enumerator.Current;
				if (!current.IsExterior && current.Bounds.Contains(position))
				{
					return true;
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return false;
	}

	public static void GatherFaces(Vector3 position, float radius, List<BlockFace> into)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		probeEntities.Clear();
		into.Clear();
		Vis.Entities(position, radius, probeEntities, 2097152, (QueryTriggerInteraction)1);
		foreach (BaseEntity probeEntity in probeEntities)
		{
			if (!((Object)(object)probeEntity == (Object)null) && !probeEntity.isClient && probeEntity.faces != null)
			{
				into.AddRange(probeEntity.faces);
			}
		}
	}

	public static void OnRegionChanged(Bounds bounds)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		if (deployableRooms.Count != 0 || playerRooms.Count != 0)
		{
			if (changedRegions.Count >= 1024)
			{
				int num = changedRegions.Count / 2;
				changedRegions.RemoveRange(0, num);
				regionsBase += num;
			}
			changedRegions.Add(bounds);
		}
	}

	public static void ForgetRooms()
	{
		deployableRooms.Clear();
		playerRooms.Clear();
		changedRegions.Clear();
		regionsBase = 0;
	}

	private static bool ChangedNear(Vector3 position, int since)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		if (since < regionsBase)
		{
			return true;
		}
		for (int i = since - regionsBase; i < changedRegions.Count; i++)
		{
			Bounds val = changedRegions[i];
			if (val.SqrDistance(position) <= 49f)
			{
				return true;
			}
		}
		return false;
	}

	public static BaseEntity FindDoor(BaseEntity host, RoomDoorwayDefinition doorwayDef, out RoomVisionBlocker visionBlocker)
	{
		visionBlocker = null;
		if (doorwayDef.DoorSocketNames == null)
		{
			return null;
		}
		BaseEntity baseEntity = null;
		List<EntityLink> entityLinks = host.GetEntityLinks();
		for (int i = 0; i < entityLinks.Count; i++)
		{
			EntityLink entityLink = entityLinks[i];
			bool flag = false;
			string[] doorSocketNames = doorwayDef.DoorSocketNames;
			foreach (string value in doorSocketNames)
			{
				if (entityLink.socket.socketName.Contains(value))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				continue;
			}
			ReadOnlySpan<EntityLink> connections = entityLink.connections;
			for (int k = 0; k < connections.Length; k++)
			{
				BaseEntity owner = connections[k].owner;
				if (!((Object)(object)owner == (Object)null) && !owner.IsDestroyed)
				{
					visionBlocker = PrefabAttribute.server.Find<RoomVisionBlocker>(owner.prefabID);
					if (visionBlocker != null)
					{
						return owner;
					}
					if ((Object)(object)baseEntity == (Object)null)
					{
						baseEntity = owner;
					}
				}
			}
		}
		return baseEntity;
	}
}
