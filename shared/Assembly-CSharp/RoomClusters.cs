using System.Collections.Generic;
using Development.Attributes;
using Facepunch;

[ResetStaticFields]
public class RoomClusters
{
	private static List<List<Room>> clusters = new List<List<Room>>();

	private static List<int> freeClusterIds = new List<int>();

	private static List<int> versions = new List<int>();

	private static int nextVersion;

	public static void Rebuild(List<Room> rooms, List<Room> changed = null)
	{
		Clear();
		foreach (Room room in rooms)
		{
			room.ClusterId = 0;
		}
		List<Room> stack = Pool.Get<List<Room>>();
		try
		{
			foreach (Room room2 in rooms)
			{
				if (room2.ClusterId == 0)
				{
					Flood(room2, stack, changed);
				}
			}
		}
		finally
		{
			Pool.FreeUnmanaged<Room>(ref stack);
		}
	}

	public static void Refresh(List<Room> seeds, IList<RoomDoorway> doorways, List<Room> changed = null)
	{
		List<Room> list = Pool.Get<List<Room>>();
		List<Room> stack = Pool.Get<List<Room>>();
		try
		{
			foreach (Room seed in seeds)
			{
				Release(seed, list);
			}
			for (int i = 0; i < doorways.Count; i++)
			{
				RoomDoorway roomDoorway = doorways[i];
				if (roomDoorway.RoomA != null && !roomDoorway.IsOpen())
				{
					Release(roomDoorway.RoomA, list);
					Release(roomDoorway.RoomB, list);
				}
			}
			foreach (Room item in list)
			{
				if (item.ClusterId == 0 && item.Faces.Count != 0)
				{
					Flood(item, stack, changed);
				}
			}
			for (int j = 0; j < doorways.Count; j++)
			{
				RoomDoorway roomDoorway2 = doorways[j];
				if (roomDoorway2.RoomA != null && roomDoorway2.IsOpen())
				{
					Merge(roomDoorway2.RoomA, roomDoorway2.RoomB, changed);
				}
			}
		}
		finally
		{
			Pool.FreeUnmanaged<Room>(ref list);
			Pool.FreeUnmanaged<Room>(ref stack);
		}
	}

	private static void Flood(Room start, List<Room> stack, List<Room> changed)
	{
		List<Room> list = Allocate(out var clusterId);
		stack.Clear();
		start.ClusterId = clusterId;
		stack.Add(start);
		while (stack.Count > 0)
		{
			Room room = stack[stack.Count - 1];
			stack.RemoveAt(stack.Count - 1);
			list.Add(room);
			Touch(clusterId);
			foreach (RoomDoorway doorway in room.Doorways)
			{
				if (!doorway.IsOpen())
				{
					continue;
				}
				Room room2 = doorway.OtherRoom(room);
				if (room2 != null && room2.ClusterId != clusterId)
				{
					if (ClusterOf(room2) != null)
					{
						Join(list, clusterId, room2.ClusterId);
						continue;
					}
					room2.ClusterId = clusterId;
					stack.Add(room2);
				}
			}
		}
		SetOpenToExterior(list, changed);
	}

	private static void Merge(Room a, Room b, List<Room> changed)
	{
		List<Room> list = ClusterOf(a);
		List<Room> list2 = ClusterOf(b);
		if (list != null && list2 != null && list != list2)
		{
			if (list.Count < list2.Count)
			{
				Room room = b;
				Room room2 = a;
				List<Room> list3 = list2;
				a = room;
				b = room2;
				list = list3;
			}
			Join(list, a.ClusterId, b.ClusterId);
			SetOpenToExterior(list, changed);
		}
	}

	private static void Join(List<Room> cluster, int clusterId, int from)
	{
		foreach (Room item in clusters[from - 1])
		{
			item.ClusterId = clusterId;
			cluster.Add(item);
		}
		Touch(clusterId);
		Free(from);
	}

	private static void Touch(int clusterId)
	{
		versions[clusterId - 1] = ++nextVersion;
	}

	public static int ClusterVersionOf(Room room)
	{
		if (room == null)
		{
			return 0;
		}
		int num = room.ClusterId - 1;
		if (num < 0 || num >= versions.Count)
		{
			return 0;
		}
		return versions[num];
	}

	private static void SetOpenToExterior(List<Room> cluster, List<Room> changed)
	{
		bool flag = false;
		foreach (Room item in cluster)
		{
			flag |= item.IsExterior;
		}
		foreach (Room item2 in cluster)
		{
			bool openToExterior = item2.OpenToExterior;
			item2.OpenToExterior = flag;
			if (changed != null && openToExterior != flag)
			{
				changed.Add(item2);
			}
		}
	}

	private static void Release(Room room, List<Room> pending)
	{
		List<Room> list = ClusterOf(room);
		if (list == null)
		{
			room.ClusterId = 0;
			pending.Add(room);
			return;
		}
		int clusterId = room.ClusterId;
		foreach (Room item in list)
		{
			item.ClusterId = 0;
			pending.Add(item);
		}
		Free(clusterId);
	}

	private static List<Room> Allocate(out int clusterId)
	{
		if (freeClusterIds.Count > 0)
		{
			clusterId = freeClusterIds[freeClusterIds.Count - 1];
			freeClusterIds.RemoveAt(freeClusterIds.Count - 1);
		}
		else
		{
			clusters.Add(null);
			versions.Add(0);
			clusterId = clusters.Count;
		}
		List<Room> list = Pool.Get<List<Room>>();
		clusters[clusterId - 1] = list;
		Touch(clusterId);
		return list;
	}

	private static void Free(int clusterId)
	{
		List<Room> list = clusters[clusterId - 1];
		Pool.FreeUnmanaged<Room>(ref list);
		clusters[clusterId - 1] = null;
		freeClusterIds.Add(clusterId);
		Touch(clusterId);
	}

	public static void FailOpen(List<Room> rooms)
	{
		Clear();
		if (rooms == null)
		{
			return;
		}
		List<Room> list = Pool.Get<List<Room>>();
		clusters.Add(list);
		versions.Add(++nextVersion);
		foreach (Room room in rooms)
		{
			room.ClusterId = 1;
			room.OpenToExterior = true;
			list.Add(room);
		}
	}

	public static List<Room> ClusterOf(Room room)
	{
		if (room == null)
		{
			return null;
		}
		int num = room.ClusterId - 1;
		if (num < 0 || num >= clusters.Count)
		{
			return null;
		}
		return clusters[num];
	}

	public static void Clear()
	{
		foreach (List<Room> cluster in clusters)
		{
			if (cluster != null)
			{
				List<Room> list = cluster;
				Pool.FreeUnmanaged<Room>(ref list);
			}
		}
		clusters.Clear();
		freeClusterIds.Clear();
		versions.Clear();
	}

	public static bool CanSee(Room viewer, Room target)
	{
		if (viewer == null || target == null)
		{
			return true;
		}
		return viewer.ClusterId == target.ClusterId;
	}

	public static bool CanSeeFrom(Room viewerRoom, Room targetRoom)
	{
		if (targetRoom == null)
		{
			return true;
		}
		if (targetRoom.OpenToExterior)
		{
			return true;
		}
		if (viewerRoom == null)
		{
			return false;
		}
		return viewerRoom.ClusterId == targetRoom.ClusterId;
	}
}
