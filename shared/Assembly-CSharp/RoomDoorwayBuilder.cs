using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public static class RoomDoorwayBuilder
{
	public static bool AddHost(List<BlockFace> hostFaces, bool permanentlyOpen)
	{
		List<(BlockFace, BlockFace)> list = Pool.Get<List<(BlockFace, BlockFace)>>();
		bool result = false;
		try
		{
			GatherOpposingPairs(hostFaces, list);
			foreach (var (blockFace, blockFace2) in list)
			{
				if (blockFace.Doorway == null && blockFace2.Doorway == null)
				{
					RoomDoorway roomDoorway = Pool.Get<RoomDoorway>();
					roomDoorway.FaceA = blockFace;
					roomDoorway.FaceB = blockFace2;
					roomDoorway.PermanentlyOpen = permanentlyOpen;
					blockFace.Doorway = roomDoorway;
					blockFace2.Doorway = roomDoorway;
					Sync(roomDoorway);
					result = true;
				}
			}
			return result;
		}
		finally
		{
			Pool.FreeUnmanaged<(BlockFace, BlockFace)>(ref list);
		}
	}

	public static void RemoveHost(List<BlockFace> hostFaces)
	{
		foreach (BlockFace hostFace in hostFaces)
		{
			if (hostFace.Doorway != null)
			{
				Release(hostFace.Doorway);
			}
		}
	}

	public static void Sync(IList<BlockFace> moved)
	{
		for (int i = 0; i < moved.Count; i++)
		{
			RoomDoorway doorway = moved[i].Doorway;
			if (doorway != null)
			{
				Sync(doorway);
			}
		}
	}

	public static void Sync(RoomDoorway doorway)
	{
		Room room = doorway.FaceA.Room;
		Room room2 = doorway.FaceB.Room;
		if (room == null || room2 == null || room == room2)
		{
			room = null;
			room2 = null;
		}
		if (doorway.RoomA != room || doorway.RoomB != room2)
		{
			Detach(doorway);
			if (room != null)
			{
				doorway.RoomA = room;
				doorway.RoomB = room2;
				room.Doorways.Add(doorway);
				room2.Doorways.Add(doorway);
			}
		}
	}

	public static void SetDoor(List<BlockFace> hostFaces, BaseEntity door, RoomVisionBlocker visionBlocker)
	{
		bool flag = visionBlocker != null;
		bool flag2 = visionBlocker != null && visionBlocker.AlwaysClosed;
		foreach (BlockFace hostFace in hostFaces)
		{
			RoomDoorway doorway = hostFace.Doorway;
			if (doorway != null && (!((Object)(object)doorway.Door == (Object)(object)door) || doorway.DoorBlocksVision != flag || doorway.DoorAlwaysClosed != flag2))
			{
				doorway.Door = door;
				doorway.DoorBlocksVision = flag;
				doorway.DoorAlwaysClosed = flag2;
				RoomOcclusionManager.OnDoorwayChanged(doorway);
			}
		}
	}

	public static void Release(RoomDoorway doorway)
	{
		Detach(doorway);
		doorway.FaceA.Doorway = null;
		doorway.FaceB.Doorway = null;
		Pool.Free<RoomDoorway>(ref doorway);
	}

	private static void Detach(RoomDoorway doorway)
	{
		if (doorway.RoomA != null)
		{
			doorway.RoomA.Doorways.Remove(doorway);
			doorway.RoomB.Doorways.Remove(doorway);
			doorway.RoomA = null;
			doorway.RoomB = null;
		}
	}

	public static void GatherOpposingPairs(List<BlockFace> faces, List<(BlockFace a, BlockFace b)> pairs)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < faces.Count; i++)
		{
			for (int j = i + 1; j < faces.Count; j++)
			{
				BlockFace blockFace = faces[i];
				BlockFace blockFace2 = faces[j];
				if (!(Vector3.Distance(blockFace.WorldCenter, blockFace2.WorldCenter) > 0.1f) && !(Vector3.Dot(blockFace.WorldNormal, blockFace2.WorldNormal) > -0.99f))
				{
					pairs.Add((blockFace, blockFace2));
				}
			}
		}
	}
}
