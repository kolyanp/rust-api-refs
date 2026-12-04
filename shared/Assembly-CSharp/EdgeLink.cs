using System;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public class EdgeLink : IPooled
{
	private const float MinEdgeOverlap = 0.05f;

	public BlockFace Face;

	public BlockEdgeDefinition EdgeDefinition;

	public BlockFace ClosestFace;

	public List<EntityLink> Links = new List<EntityLink>();

	public List<BlockFace> OwnBlockFaces = new List<BlockFace>();

	private List<EdgeLink> connectedEdges = new List<EdgeLink>();

	public void Init(BaseEntity entity, BlockFace face, BlockEdgeDefinition edgeDefinition)
	{
		Face = face;
		EdgeDefinition = edgeDefinition;
		if (edgeDefinition.Sockets == null)
		{
			return;
		}
		List<EntityLink> entityLinks = entity.GetEntityLinks(linkToNeighbours: false);
		EdgeSocket[] sockets = edgeDefinition.Sockets;
		foreach (EdgeSocket edgeSocket in sockets)
		{
			if (edgeSocket.SocketBase == null)
			{
				continue;
			}
			foreach (EntityLink item in entityLinks)
			{
				if (item.socket == edgeSocket.SocketBase)
				{
					Links.Add(item);
				}
			}
		}
	}

	public void ResolveOwnFaces(List<BlockFace> entityFaces)
	{
		OwnBlockFaces.Clear();
		if (EdgeDefinition == null)
		{
			return;
		}
		for (int i = 0; i < entityFaces.Count; i++)
		{
			BlockFace blockFace = entityFaces[i];
			if (blockFace == Face || blockFace.FaceDefinition?.edges == null)
			{
				continue;
			}
			BlockEdgeDefinition[] edges = blockFace.FaceDefinition.edges;
			for (int j = 0; j < edges.Length; j++)
			{
				if (edges[j] == EdgeDefinition)
				{
					OwnBlockFaces.Add(blockFace);
					break;
				}
			}
		}
	}

	public void InitSynthetic(BlockFace face)
	{
		Face = face;
	}

	void IPooled.EnterPool()
	{
		Face = null;
		EdgeDefinition = null;
		ClosestFace = null;
		Links.Clear();
		OwnBlockFaces.Clear();
		connectedEdges.Clear();
	}

	void IPooled.LeavePool()
	{
	}

	public BlockFace FindClosestFace()
	{
		connectedEdges.Clear();
		for (int i = 0; i < Links.Count; i++)
		{
			ReadOnlySpan<EntityLink> connections = Links[i].connections;
			for (int j = 0; j < connections.Length; j++)
			{
				List<EdgeLink> edges = connections[j].edges;
				for (int k = 0; k < edges.Count; k++)
				{
					EdgeLink edgeLink = edges[k];
					if (edgeLink != this && !connectedEdges.Contains(edgeLink))
					{
						connectedEdges.Add(edgeLink);
					}
				}
			}
		}
		BlockFace closestFace = null;
		int closestAngle = 400;
		float closestAngleDistance = 100f;
		for (int l = 0; l < connectedEdges.Count; l++)
		{
			Consider(connectedEdges[l].Face, ref closestFace, ref closestAngle, ref closestAngleDistance);
		}
		if (closestFace != null)
		{
			return closestFace;
		}
		for (int m = 0; m < connectedEdges.Count; m++)
		{
			if (GetAngle(Face, connectedEdges[m].Face).HasValue)
			{
				return null;
			}
		}
		for (int n = 0; n < OwnBlockFaces.Count; n++)
		{
			Consider(OwnBlockFaces[n], ref closestFace, ref closestAngle, ref closestAngleDistance);
		}
		return closestFace;
	}

	private void Consider(BlockFace candidate, ref BlockFace closestFace, ref int closestAngle, ref float closestAngleDistance)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		float? angle = GetAngle(Face, candidate);
		if (angle.HasValue && SharesEdge(Face, candidate, EdgeDefinition))
		{
			int num = Mathf.RoundToInt(angle.Value);
			float num2 = Vector3.Distance(Face.WorldCenter, candidate.WorldCenter);
			if (num <= closestAngle && (num != closestAngle || (!(num2 > closestAngleDistance) && (num2 != closestAngleDistance || IsOrderedBefore(candidate, closestFace)))))
			{
				closestAngle = num;
				closestAngleDistance = num2;
				closestFace = candidate;
			}
		}
	}

	private static bool SharesEdge(BlockFace face, BlockFace candidate, BlockEdgeDefinition edge)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)face.Entity == (Object)null || (Object)(object)candidate.Entity == (Object)null || face.FaceDefinition?.Outline == null || candidate.FaceDefinition?.Outline == null)
		{
			return true;
		}
		if ((Object)(object)face.Entity == (Object)(object)candidate.Entity)
		{
			return true;
		}
		Vector3 line = Vector3.Cross(face.WorldNormal, candidate.WorldNormal);
		if (line.sqrMagnitude < 0.0001f && edge != null)
		{
			line = SideAlong(face, ((Component)face.Entity).transform.TransformPoint(edge.LocalCenter));
		}
		if (line.sqrMagnitude < 0.0001f)
		{
			return true;
		}
		line.Normalize();
		ProjectOutline(face, line, out var min, out var max);
		ProjectOutline(candidate, line, out var min2, out var max2);
		return Mathf.Min(max, max2) - Mathf.Max(min, min2) > 0.05f;
	}

	private static Vector3 SideAlong(BlockFace face, Vector3 edgePoint)
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = ((Component)face.Entity).transform;
		Vector3[] outline = face.FaceDefinition.Outline;
		Vector3 result = Vector3.zero;
		float num = float.MaxValue;
		for (int i = 0; i < outline.Length; i++)
		{
			Vector3 val = transform.TransformPoint(outline[i]);
			Vector3 val2 = transform.TransformPoint(outline[(i + 1) % outline.Length]);
			float num2 = Vector3.Distance(edgePoint, (val + val2) * 0.5f);
			if (num2 < num)
			{
				num = num2;
				result = val2 - val;
			}
		}
		return result;
	}

	private static void ProjectOutline(BlockFace face, Vector3 line, out float min, out float max)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		Transform transform = ((Component)face.Entity).transform;
		Vector3[] outline = face.FaceDefinition.Outline;
		min = float.MaxValue;
		max = float.MinValue;
		for (int i = 0; i < outline.Length; i++)
		{
			float num = Vector3.Dot(transform.TransformPoint(outline[i]), line);
			min = Mathf.Min(min, num);
			max = Mathf.Max(max, num);
		}
	}

	private static bool IsOrderedBefore(BlockFace a, BlockFace b)
	{
		if (a.BlockId != b.BlockId)
		{
			return a.BlockId < b.BlockId;
		}
		return a.Key < b.Key;
	}

	public static float? GetAngle(BlockFace face1, BlockFace face2)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		return AngleCalculator.Calculate(face1.WorldNormal, face2.WorldNormal, face1.WorldCenter, face2.WorldCenter);
	}
}
