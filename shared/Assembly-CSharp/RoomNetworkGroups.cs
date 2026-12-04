using System;
using System.Collections.Generic;
using ConVar;
using Development.Attributes;
using Facepunch;
using Network;
using Network.Visibility;
using UnityEngine;

[ResetStaticFields]
public class RoomNetworkGroups
{
	private struct Allocation
	{
		public int Index;

		public int LastSeenPartition;
	}

	private readonly struct RoomIdSet(List<ulong> roomIds) : IEquatable<RoomIdSet>
	{
		public readonly List<ulong> RoomIds = roomIds;

		public bool Equals(RoomIdSet other)
		{
			if (RoomIds.Count != other.RoomIds.Count)
			{
				return false;
			}
			for (int i = 0; i < RoomIds.Count; i++)
			{
				if (RoomIds[i] != other.RoomIds[i])
				{
					return false;
				}
			}
			return true;
		}

		public override bool Equals(object obj)
		{
			if (obj is RoomIdSet other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			int num = RoomIds.Count;
			for (int i = 0; i < RoomIds.Count; i++)
			{
				num = num * 31 + RoomIds[i].GetHashCode();
			}
			return num;
		}
	}

	private struct BoundaryLink
	{
		public int Index;

		public ulong Other;

		public RoomIdSet Set;
	}

	private struct TouchedRooms
	{
		private ulong a;

		private ulong b;

		private List<ulong> extra;

		private bool staysOnGrid;

		public bool Add(Room room)
		{
			if (staysOnGrid)
			{
				return false;
			}
			if (room == null || room.OpenToExterior || room.Id == 0L)
			{
				staysOnGrid = true;
				return false;
			}
			if (a == 0L || room.Id == a)
			{
				a = room.Id;
				return true;
			}
			if (b == 0L || room.Id == b)
			{
				b = room.Id;
				return true;
			}
			if (extra == null)
			{
				extra = Pool.Get<List<ulong>>();
			}
			if (!extra.Contains(room.Id))
			{
				MultiRoomBlocks++;
				extra.Add(room.Id);
			}
			return true;
		}

		public int Resolve()
		{
			try
			{
				if (staysOnGrid)
				{
					return 0;
				}
				if (a == 0L)
				{
					return 0;
				}
				if (extra != null)
				{
					return BoundarySet(a, b, extra);
				}
				return Boundary(a, (b == 0L) ? a : b);
			}
			finally
			{
				if (extra != null)
				{
					Pool.FreeUnmanaged<ulong>(ref extra);
				}
			}
		}
	}

	public const int Grid = 0;

	private const int RoomIdRetentionPartitions = 64;

	private static Dictionary<ulong, Allocation> contentsGroups = new Dictionary<ulong, Allocation>();

	private static Dictionary<(ulong, ulong), Allocation> boundaryGroups = new Dictionary<(ulong, ulong), Allocation>();

	private static Dictionary<RoomIdSet, Allocation> boundarySets = new Dictionary<RoomIdSet, Allocation>();

	private static Dictionary<ulong, List<BoundaryLink>> boundariesByRoomId = new Dictionary<ulong, List<BoundaryLink>>();

	private static int nextIndex = 1;

	private static bool exhaustionLogged;

	private static HashSet<ulong> liveRoomIds = new HashSet<ulong>();

	private static ListHashSet<ulong> unclaimed = new ListHashSet<ulong>();

	public static int MultiRoomBlocks;

	public static int SpanningDeployables;

	private static List<Bounds> changedRegions = new List<Bounds>();

	private static int regionsBase;

	private const int MaxChangedRegions = 1024;

	public static int Version { get; private set; }

	public static int RegionCount => regionsBase + changedRegions.Count;

	public static int ContentsGroupCount => contentsGroups.Count;

	public static int BoundaryGroupCount => boundaryGroups.Count + boundarySets.Count;

	public static int AllocatedGroups => nextIndex - 1;

	public static bool IsEnabled
	{
		get
		{
			if (RoomOcclusion.occlusion >= 2 && RoomOcclusionManager.PartitionIsLive)
			{
				return !RoomOcclusionManager.FailedOpen;
			}
			return false;
		}
	}

	public static void Changed()
	{
		Version++;
	}

	public static bool ChangedNear(Vector3 position, float reach, int since)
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
			if (val.SqrDistance(position) <= reach * reach)
			{
				return true;
			}
		}
		return false;
	}

	private static void LogChangedRegion(Room room)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		OnRegionChanged(room.Bounds);
	}

	public static void OnRegionChanged(Bounds bounds)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (changedRegions.Count >= 1024)
		{
			int num = changedRegions.Count / 2;
			changedRegions.RemoveRange(0, num);
			regionsBase += num;
		}
		changedRegions.Add(bounds);
	}

	public static void AssignGroups(List<Room> rooms)
	{
		HashSet<ulong> hashSet = liveRoomIds;
		liveRoomIds = Pool.Get<HashSet<ulong>>();
		foreach (Room room in rooms)
		{
			Claim(room);
		}
		foreach (ulong item in hashSet)
		{
			if (!liveRoomIds.Contains(item))
			{
				Release(item);
			}
		}
		Pool.FreeUnmanaged<ulong>(ref hashSet);
		Prune();
	}

	public static void ReassignGroups(List<Room> rooms)
	{
		foreach (Room room in rooms)
		{
			if (room.ClaimedId != 0L && room.ClaimedId != Claimable(room))
			{
				liveRoomIds.Remove(room.ClaimedId);
				Release(room.ClaimedId);
				room.ClaimedId = 0uL;
			}
		}
		foreach (Room room2 in rooms)
		{
			Claim(room2);
		}
		Prune();
	}

	private static void Claim(Room room)
	{
		room.ClaimedId = (Assign(room) ? room.Id : 0);
		if (room.ClaimedId != 0L)
		{
			liveRoomIds.Add(room.ClaimedId);
		}
	}

	private static void Release(ulong roomId)
	{
		unclaimed.TryAdd(roomId);
		if (contentsGroups.TryGetValue(roomId, out var value))
		{
			value.LastSeenPartition = RoomOcclusionManager.PartitionVersion;
			contentsGroups[roomId] = value;
		}
	}

	private static void Track(ulong roomId)
	{
		if (!liveRoomIds.Contains(roomId))
		{
			unclaimed.TryAdd(roomId);
		}
	}

	private static ulong Claimable(Room room)
	{
		if (!room.IsExterior && room.Faces.Count != 0)
		{
			return room.Id;
		}
		return 0uL;
	}

	private static bool Assign(Room room)
	{
		int networkGroupIndex = room.NetworkGroupIndex;
		room.NetworkGroupIndex = 0;
		ulong num = Claimable(room);
		if (num != 0L)
		{
			int networkGroupIndex2 = Contents(num);
			if (!room.OpenToExterior)
			{
				room.NetworkGroupIndex = networkGroupIndex2;
			}
		}
		if (room.NetworkGroupIndex != networkGroupIndex)
		{
			LogChangedRegion(room);
		}
		return num != 0;
	}

	private static int GetOrMint<TKey>(Dictionary<TKey, Allocation> table, TKey key, out bool minted)
	{
		if (table.TryGetValue(key, out var value))
		{
			value.LastSeenPartition = RoomOcclusionManager.PartitionVersion;
			table[key] = value;
			minted = false;
			return value.Index;
		}
		int num = Mint();
		if (num == 0)
		{
			minted = false;
			return 0;
		}
		table[key] = new Allocation
		{
			Index = num,
			LastSeenPartition = RoomOcclusionManager.PartitionVersion
		};
		minted = true;
		return num;
	}

	private static int Contents(ulong roomId)
	{
		if (roomId == 0L)
		{
			return 0;
		}
		int orMint = GetOrMint(contentsGroups, roomId, out var minted);
		if (minted)
		{
			Track(roomId);
		}
		return orMint;
	}

	private static int Boundary(ulong a, ulong b)
	{
		if (a == 0L || b == 0L)
		{
			return 0;
		}
		if (a == b)
		{
			return Contents(a);
		}
		(ulong, ulong) tuple = ((a < b) ? (a, b) : (b, a));
		int orMint = GetOrMint(boundaryGroups, tuple, out var minted);
		if (minted)
		{
			Link(tuple.Item1, new BoundaryLink
			{
				Index = orMint,
				Other = tuple.Item2
			});
			ulong item = tuple.Item2;
			BoundaryLink link = new BoundaryLink
			{
				Index = orMint
			};
			(link.Other, _) = tuple;
			Link(item, link);
		}
		return orMint;
	}

	private static int BoundarySet(ulong a, ulong b, List<ulong> extra)
	{
		List<ulong> list = Pool.Get<List<ulong>>();
		if (a != 0L)
		{
			list.Add(a);
		}
		if (b != 0L)
		{
			list.Add(b);
		}
		list.AddRange(extra);
		list.Sort();
		RoomIdSet roomIdSet = new RoomIdSet(list);
		int orMint = GetOrMint(boundarySets, roomIdSet, out var minted);
		if (!minted)
		{
			Pool.FreeUnmanaged<ulong>(ref list);
			return orMint;
		}
		foreach (ulong item in list)
		{
			Link(item, new BoundaryLink
			{
				Index = orMint,
				Set = roomIdSet
			});
		}
		return orMint;
	}

	private static void Link(ulong roomId, BoundaryLink link)
	{
		if (!boundariesByRoomId.TryGetValue(roomId, out var value))
		{
			value = new List<BoundaryLink>();
			boundariesByRoomId[roomId] = value;
		}
		value.Add(link);
		Track(roomId);
		Version++;
	}

	private static void Unlink(ulong roomId, int index)
	{
		if (!boundariesByRoomId.TryGetValue(roomId, out var value))
		{
			return;
		}
		for (int i = 0; i < value.Count; i++)
		{
			if (value[i].Index == index)
			{
				value.RemoveAt(i);
				break;
			}
		}
		if (value.Count == 0)
		{
			boundariesByRoomId.Remove(roomId);
		}
		Version++;
	}

	private static int Mint()
	{
		if (nextIndex >= 6553600)
		{
			if (!exhaustionLogged)
			{
				exhaustionLogged = true;
				Debug.LogError((object)"Interior occlusion ran out of room network group ids - everything from here stays on the grid");
			}
			return 0;
		}
		return nextIndex++;
	}

	private static void Prune()
	{
		for (int num = unclaimed.Count - 1; num >= 0; num--)
		{
			ulong num2 = unclaimed[num];
			if (liveRoomIds.Contains(num2) || PruneRoomId(num2))
			{
				unclaimed.RemoveAt(num);
			}
		}
	}

	private static bool PruneRoomId(ulong roomId)
	{
		if (contentsGroups.TryGetValue(roomId, out var value) && IsStale(value))
		{
			contentsGroups.Remove(roomId);
		}
		if (boundariesByRoomId.TryGetValue(roomId, out var value2))
		{
			for (int num = value2.Count - 1; num >= 0; num--)
			{
				BoundaryLink boundaryLink = value2[num];
				if (boundaryLink.Set.RoomIds != null)
				{
					if (IsStale(boundarySets[boundaryLink.Set]))
					{
						boundarySets.Remove(boundaryLink.Set);
						foreach (ulong roomId2 in boundaryLink.Set.RoomIds)
						{
							Unlink(roomId2, boundaryLink.Index);
						}
						List<ulong> roomIds = boundaryLink.Set.RoomIds;
						Pool.FreeUnmanaged<ulong>(ref roomIds);
					}
				}
				else
				{
					(ulong, ulong) key = ((roomId < boundaryLink.Other) ? (roomId, boundaryLink.Other) : (boundaryLink.Other, roomId));
					if (IsStale(boundaryGroups[key]))
					{
						boundaryGroups.Remove(key);
						Unlink(key.Item1, boundaryLink.Index);
						Unlink(key.Item2, boundaryLink.Index);
					}
				}
			}
		}
		if (!contentsGroups.ContainsKey(roomId))
		{
			return !boundariesByRoomId.ContainsKey(roomId);
		}
		return false;
	}

	private static bool IsStale(Allocation allocation)
	{
		return RoomOcclusionManager.PartitionVersion - allocation.LastSeenPartition >= 64;
	}

	public static int TargetGroup(BaseEntity entity)
	{
		if (!IsEnabled)
		{
			return 0;
		}
		if ((Object)(object)entity == (Object)null || entity.IsDestroyed)
		{
			return 0;
		}
		if (!entity.SupportsRoomOcclusion())
		{
			return 0;
		}
		if (entity is BuildingBlock)
		{
			return GroupForBlock(entity.faces);
		}
		if (!DeployablesEnabled(entity))
		{
			return 0;
		}
		BaseEntity baseEntity = RoomLookup.FindDoorwayHost(entity);
		if ((Object)(object)baseEntity != (Object)null)
		{
			return GroupForBlock(baseEntity.faces);
		}
		List<Room> list = Pool.Get<List<Room>>();
		try
		{
			RoomLookup.GetRoomsForDeployable(entity, list);
			return GroupForDeployable(list);
		}
		finally
		{
			Pool.FreeUnmanaged<Room>(ref list);
		}
	}

	private static bool DeployablesEnabled(BaseEntity entity)
	{
		int occlusion_deployables = RoomOcclusion.occlusion_deployables;
		if (occlusion_deployables <= 0)
		{
			return false;
		}
		if (entity is IOEntity)
		{
			return occlusion_deployables >= 2;
		}
		return true;
	}

	public static int GroupForBlock(List<BlockFace> faces)
	{
		if (faces == null || faces.Count == 0)
		{
			return 0;
		}
		TouchedRooms touchedRooms = default;
		foreach (BlockFace face in faces)
		{
			if (!touchedRooms.Add(face.Room))
			{
				break;
			}
		}
		return touchedRooms.Resolve();
	}

	public static int GroupForDeployable(List<Room> rooms)
	{
		if (rooms == null || rooms.Count == 0)
		{
			return 0;
		}
		TouchedRooms touchedRooms = default;
		foreach (Room room in rooms)
		{
			if (!touchedRooms.Add(room))
			{
				break;
			}
		}
		return touchedRooms.Resolve();
	}

	public static int GroupForDeployable(Room room)
	{
		if (room == null || room.OpenToExterior || room.Id == 0L)
		{
			return 0;
		}
		return Contents(room.Id);
	}

	public static void ReleaseAll(List<Room> rooms)
	{
		if (rooms == null)
		{
			return;
		}
		foreach (Room room in rooms)
		{
			room.NetworkGroupIndex = 0;
		}
	}

	public static Group Resolve(int index)
	{
		if (index == 0)
		{
			return null;
		}
		return Net.sv?.visibility?.Get(NetworkVisibilityGrid.RoomGroupId(index));
	}

	public static Group GroupFor(BaseEntity entity)
	{
		return Resolve(TargetGroup(entity));
	}

	public static bool IsRoomGroup(Group group)
	{
		if (group != null)
		{
			return NetworkVisibilityGrid.IsRoomGroupId(group.ID);
		}
		return false;
	}

	public static void GatherVisibleGroups(Room bodyRoom, Room remoteRoom, ListHashSet<Group> into)
	{
		ListHashSet<int> val = Pool.Get<ListHashSet<int>>();
		try
		{
			GatherVisibleIndices(bodyRoom, remoteRoom, val);
			Resolve(val, into);
		}
		finally
		{
			Pool.FreeUnmanaged<int>(ref val);
		}
	}

	public static void GatherVisibleIndices(Room bodyRoom, Room remoteRoom, ListHashSet<int> into)
	{
		AddCluster(bodyRoom, into);
		AddCluster(remoteRoom, into);
	}

	private static void AddCluster(Room viewer, ListHashSet<int> into)
	{
		if (viewer == null)
		{
			return;
		}
		List<Room> list = RoomClusters.ClusterOf(viewer);
		if (list == null)
		{
			AddRoom(viewer, into);
			return;
		}
		foreach (Room item in list)
		{
			AddRoom(item, into);
		}
	}

	public static void GatherGroupsNear(Vector3 position, float range, ListHashSet<Group> into)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		GatherGroupsNear(position, range, into, out var _);
	}

	public static void GatherGroupsNear(Vector3 position, float range, ListHashSet<Group> into, out float margin)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		margin = float.PositiveInfinity;
		if (range <= 0f)
		{
			return;
		}
		RoomSpatialIndex roomIndex = RoomOcclusionManager.RoomIndex;
		if (roomIndex == null)
		{
			return;
		}
		ListHashSet<Room> val = Pool.Get<ListHashSet<Room>>();
		ListHashSet<int> val2 = Pool.Get<ListHashSet<int>>();
		try
		{
			roomIndex.Gather(position, range, val);
			margin = RoomSpatialIndex.Slack(position, range);
			GatherNearbyIndices((IList<Room>)val, position, range, val2, ref margin);
			Resolve(val2, into);
		}
		finally
		{
			Pool.FreeUnmanaged<Room>(ref val);
			Pool.FreeUnmanaged<int>(ref val2);
		}
	}

	public static void GatherNearbyIndices(IList<Room> rooms, Vector3 position, float range, ListHashSet<int> into)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		float margin = float.PositiveInfinity;
		GatherNearbyIndices(rooms, position, range, into, ref margin);
	}

	public static void GatherNearbyIndices(IList<Room> rooms, Vector3 position, float range, ListHashSet<int> into, ref float margin)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		if (rooms == null || range <= 0f)
		{
			return;
		}
		float num = range * range;
		for (int i = 0; i < rooms.Count; i++)
		{
			Room room = rooms[i];
			float num2 = room.Bounds.SqrDistance(position);
			if (room.NetworkGroupIndex != 0 || (room.Id != 0L && boundariesByRoomId.ContainsKey(room.Id)))
			{
				margin = Mathf.Min(margin, Mathf.Abs(Mathf.Sqrt(num2) - range));
			}
			if (!(num2 > num))
			{
				AddRoom(room, into);
			}
		}
	}

	private static void AddRoom(Room room, ListHashSet<int> into)
	{
		Add(room.NetworkGroupIndex, into);
		AddBoundaries(room.Id, into);
	}

	private static void AddBoundaries(ulong roomId, ListHashSet<int> into)
	{
		if (roomId == 0L || !boundariesByRoomId.TryGetValue(roomId, out var value))
		{
			return;
		}
		foreach (BoundaryLink item in value)
		{
			Add(item.Index, into);
		}
	}

	private static void Add(int index, ListHashSet<int> into)
	{
		if (index != 0)
		{
			into.TryAdd(index);
		}
	}

	private static void Resolve(ListHashSet<int> indices, ListHashSet<Group> into)
	{
		for (int i = 0; i < indices.Count; i++)
		{
			Group obj = Resolve(indices[i]);
			if (obj != null)
			{
				into.TryAdd(obj);
			}
		}
	}

	public static void Shutdown()
	{
		contentsGroups.Clear();
		boundaryGroups.Clear();
		foreach (KeyValuePair<RoomIdSet, Allocation> boundarySet in boundarySets)
		{
			List<ulong> roomIds = boundarySet.Key.RoomIds;
			Pool.FreeUnmanaged<ulong>(ref roomIds);
		}
		boundarySets.Clear();
		boundariesByRoomId.Clear();
		liveRoomIds.Clear();
		unclaimed.Clear();
		changedRegions.Clear();
		regionsBase = 0;
		nextIndex = 1;
		exhaustionLogged = false;
		Version++;
		MultiRoomBlocks = 0;
		SpanningDeployables = 0;
	}
}
