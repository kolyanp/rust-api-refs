using Facepunch;
using UnityEngine;

public class RoomDoorway : IPooled
{
	public Room RoomA;

	public Room RoomB;

	public BlockFace FaceA;

	public BlockFace FaceB;

	public bool PermanentlyOpen;

	public BaseEntity Door;

	public bool DoorBlocksVision;

	public bool DoorAlwaysClosed;

	public bool? OverrideOpen;

	public const float SpanDepth = 0.1f;

	public const float SpanReach = 1.5f;

	public bool IsOpen()
	{
		if (OverrideOpen.HasValue)
		{
			return OverrideOpen.Value;
		}
		bool doorIsOpen = (Object)(object)Door != (Object)null && !DoorAlwaysClosed && DoorIsOpen(Door);
		return ComputeOpen(PermanentlyOpen, (Object)(object)Door != (Object)null, DoorBlocksVision, doorIsOpen);
	}

	public static bool DoorIsOpen(BaseEntity door)
	{
		if (!door.IsOpen())
		{
			if (door is Door door2)
			{
				return door2.IsDoorHatchOpen();
			}
			return false;
		}
		return true;
	}

	public static bool ComputeOpen(bool permanentlyOpen, bool hasDoor, bool doorBlocksVision, bool doorIsOpen)
	{
		if (permanentlyOpen)
		{
			return true;
		}
		if (!hasDoor)
		{
			return true;
		}
		if (!doorBlocksVision)
		{
			return true;
		}
		return doorIsOpen;
	}

	public static bool SpansPlane(OBB bounds, Vector3 planePoint, Vector3 planeNormal)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		if (bounds.SqrDistance(planePoint) > 2.25f)
		{
			return false;
		}
		Vector3 normalized = planeNormal.normalized;
		float num = ProjectedExtent(bounds, normalized);
		float num2 = Vector3.Dot(bounds.position - planePoint, normalized);
		return num - Mathf.Abs(num2) >= 0.1f;
	}

	public static float ProjectedExtent(OBB bounds, Vector3 direction)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		return Mathf.Abs(Vector3.Dot(bounds.extents.x * bounds.right, direction)) + Mathf.Abs(Vector3.Dot(bounds.extents.y * bounds.up, direction)) + Mathf.Abs(Vector3.Dot(bounds.extents.z * bounds.forward, direction));
	}

	public Room OtherRoom(Room room)
	{
		if (room == RoomA)
		{
			return RoomB;
		}
		if (room == RoomB)
		{
			return RoomA;
		}
		return null;
	}

	void IPooled.EnterPool()
	{
		RoomA = null;
		RoomB = null;
		FaceA = null;
		FaceB = null;
		PermanentlyOpen = false;
		Door = null;
		DoorBlocksVision = false;
		DoorAlwaysClosed = false;
		OverrideOpen = null;
	}

	void IPooled.LeavePool()
	{
	}
}
