using System;
using System.Collections.Generic;
using System.Threading;
using Development.Attributes;
using Facepunch;
using UnityEngine;

[ResetStaticFields]
public class BlockFace : IPooled
{
	public BaseEntity Entity;

	public BlockFaceDefinition FaceDefinition;

	public ulong Key;

	public ulong BlockId;

	private static long nextKey;

	public Room Room;

	public RoomDoorway Doorway;

	public Vector3 WorldCenter;

	public Vector3 WorldNormal;

	public Dictionary<BlockFace, int> ConnectedFaces = new Dictionary<BlockFace, int>();

	public List<EdgeLink> Edges = new List<EdgeLink>();

	public bool SealsRoom
	{
		get
		{
			if (!(FaceDefinition == null))
			{
				return FaceDefinition.SealsRoom;
			}
			return true;
		}
	}

	public static event Action<BlockFace> OnConnectionsChanged;

	public void Init(BaseEntity entity, BlockFaceDefinition faceDefinition)
	{
		Entity = entity;
		BlockId = entity.net.ID.Value;
		FaceDefinition = faceDefinition;
		CaptureTransform();
		BlockEdgeDefinition[] edges = faceDefinition.edges;
		foreach (BlockEdgeDefinition edgeDefinition in edges)
		{
			EdgeLink edgeLink = Pool.Get<EdgeLink>();
			edgeLink.Init(entity, this, edgeDefinition);
			Edges.Add(edgeLink);
		}
	}

	public void InitSynthetic(Vector3 worldCenter, Vector3 worldNormal)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		WorldCenter = worldCenter;
		WorldNormal = worldNormal.normalized;
	}

	public void CaptureTransform()
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)Entity == (Object)null))
		{
			Transform transform = ((Component)Entity).transform;
			WorldCenter = transform.TransformPoint(FaceDefinition.LocalCenter);
			WorldNormal = transform.TransformDirection(FaceDefinition.LocalNormal);
		}
	}

	public float SqrDistance(Vector3 position, out float sqrOverhang)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] array = ((FaceDefinition == null) ? null : FaceDefinition.Outline);
		sqrOverhang = 0f;
		if ((Object)(object)Entity == (Object)null || array == null || array.Length < 3)
		{
			Vector3 val = position - WorldCenter;
			return val.sqrMagnitude;
		}
		Vector3 val2 = ((Component)Entity).transform.InverseTransformPoint(position);
		Vector3 val3 = Vector3.zero;
		float num = float.MaxValue;
		for (int i = 1; i < array.Length - 1; i++)
		{
			Triangle val4 = new Triangle(array[0], array[i], array[i + 1]);
			Vector3 val5 = val2 - val4.ClosestPoint(val2);
			if (!(val5.sqrMagnitude >= num))
			{
				val3 = val5;
				num = val5.sqrMagnitude;
			}
		}
		float num2 = Vector3.Dot(val3, FaceDefinition.LocalNormal);
		sqrOverhang = Mathf.Max(0f, num - num2 * num2);
		return num;
	}

	public bool Spans(OBB bounds)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		if (!RoomDoorway.SpansPlane(bounds, WorldCenter, WorldNormal))
		{
			return false;
		}
		if (Doorway == null && !ReachesPastBlock(bounds))
		{
			return false;
		}
		SqrDistance(bounds.position, out var sqrOverhang);
		return sqrOverhang <= 0.010000001f;
	}

	private bool ReachesPastBlock(OBB bounds)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)Entity == (Object)null)
		{
			return false;
		}
		OBB val = Entity.WorldSpaceBounds();
		float num = Vector3.Dot(val.position, WorldNormal) + RoomDoorway.ProjectedExtent(val, WorldNormal);
		return Vector3.Dot(bounds.position, WorldNormal) + RoomDoorway.ProjectedExtent(bounds, WorldNormal) - num >= 0.1f;
	}

	void IPooled.EnterPool()
	{
		Key = 0uL;
		BlockId = 0uL;
		Entity = null;
		FaceDefinition = null;
		Room = null;
		Doorway = null;
		ConnectedFaces.Clear();
		Edges.Clear();
	}

	void IPooled.LeavePool()
	{
		Key = (ulong)Interlocked.Increment(ref nextKey);
	}

	public void RefreshFaceLinks()
	{
		List<BlockFace> list = Pool.Get<List<BlockFace>>();
		List<BlockFace> list2 = Pool.Get<List<BlockFace>>();
		try
		{
			list.Add(this);
			while (list.Count > 0)
			{
				int index = list.Count - 1;
				BlockFace blockFace = list[index];
				list.RemoveAt(index);
				list2.Clear();
				blockFace.RefreshOwnLinks(list2);
				for (int num = list2.Count - 1; num >= 0; num--)
				{
					list.Add(list2[num]);
				}
			}
		}
		finally
		{
			Pool.FreeUnmanaged<BlockFace>(ref list2);
			Pool.FreeUnmanaged<BlockFace>(ref list);
		}
	}

	public static void RefreshFaceLinks(IList<BlockFace> faces)
	{
		List<BlockFace> list = Pool.Get<List<BlockFace>>();
		try
		{
			for (int i = 0; i < faces.Count; i++)
			{
				list.Clear();
				faces[i].RefreshOwnLinks(list);
			}
		}
		finally
		{
			Pool.FreeUnmanaged<BlockFace>(ref list);
		}
	}

	private void RefreshOwnLinks(List<BlockFace> neighbours)
	{
		CaptureTransform();
		foreach (EdgeLink edge in Edges)
		{
			BlockFace closestFace = edge.ClosestFace;
			BlockFace blockFace = edge.FindClosestFace();
			if (closestFace == blockFace)
			{
				continue;
			}
			edge.ClosestFace = blockFace;
			if (closestFace != null)
			{
				closestFace.DisconnectFace(this);
				DisconnectFace(closestFace);
			}
			if (blockFace != null)
			{
				blockFace.ConnectFace(this);
				ConnectFace(blockFace);
				if (!neighbours.Contains(blockFace))
				{
					neighbours.Add(blockFace);
				}
			}
		}
	}

	public static void NotifyConnectionsChanged(BlockFace face)
	{
		OnConnectionsChanged?.Invoke(face);
	}

	public void ConnectFace(BlockFace face)
	{
		ConnectedFaces.TryGetValue(face, out var value);
		value++;
		ConnectedFaces[face] = value;
		OnConnectionsChanged?.Invoke(this);
	}

	public void DisconnectFace(BlockFace face)
	{
		if (!ConnectedFaces.TryGetValue(face, out var value))
		{
			Debug.LogError((object)("Removing face connection between '" + FaceDefinition?.localName + "' and '" + face.FaceDefinition?.localName + "' but it isn't in the dictionary (ref counting mess up?)"));
		}
		else
		{
			value--;
			if (value == 0)
			{
				ConnectedFaces.Remove(face);
			}
			else
			{
				ConnectedFaces[face] = value;
			}
			OnConnectionsChanged?.Invoke(this);
		}
	}

	public void DDraw(BasePlayer player, Color color, float duration, bool drawNormal = true, string label = null)
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		if (FaceDefinition?.Outline == null || (Object)(object)Entity == (Object)null)
		{
			return;
		}
		Vector3[] outline = FaceDefinition.Outline;
		if (outline.Length >= 2)
		{
			Transform transform = ((Component)Entity).transform;
			Vector3 val = WorldNormal * 0.2f;
			Vector3 start = OutlinePoint(transform, outline[^1], val, 0.12f);
			for (int i = 0; i < outline.Length; i++)
			{
				Vector3 val2 = OutlinePoint(transform, outline[i], val, 0.12f);
				UnityEngine.DDraw.Line(player, start, val2, color, duration);
				start = val2;
			}
			if (drawNormal)
			{
				Vector3 val3 = WorldCenter + val;
				UnityEngine.DDraw.Arrow(player, val3, val3 + WorldNormal * 0.4f, color, duration, 0.08f);
			}
			if (!string.IsNullOrEmpty(label))
			{
				UnityEngine.DDraw.Text(player, WorldCenter + val + WorldNormal * 0.5f, label, color, duration, distanceFade: true, zTest: true, 1.5f);
			}
		}
	}

	private Vector3 OutlinePoint(Transform transform, Vector3 localPoint, Vector3 push, float inset)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		return Vector3.Lerp(transform.TransformPoint(localPoint), WorldCenter, inset) + push;
	}
}
