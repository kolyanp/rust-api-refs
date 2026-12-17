using System;
using UnityEngine;

public class TreeMarkerData : PrefabAttribute, IServerComponent
{
	[Serializable]
	public struct MarkerLocation
	{
		public Vector3 LocalPosition;

		public Vector3 LocalNormal;
	}

	[Serializable]
	public struct GenerationArc
	{
		public Vector3 CentrePoint;

		public float Radius;

		public Vector3 Rotation;

		public int OverrideCount;
	}

	public GenerationArc[] GenerationArcs;

	public MarkerLocation[] Markers;

	public Vector3 GenerationStartPoint = Vector3.up * 2f;

	public float GenerationRadius = 2f;

	public float MaxY = 1.7f;

	public float MinY = 0.2f;

	public bool ProcessAngleChecks;

	public float HotspotPadding;

	public const int RecentMarkerCount = 4;

	protected override Type GetIndexedType()
	{
		return typeof(TreeMarkerData);
	}

	private bool IsMarkerAboveTerrain(int index, Transform tree)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		return ResourceEntity.IsAboveTerrain(tree.TransformPoint(Markers[index].LocalPosition));
	}

	private bool IsValidMarker(int index, Transform tree)
	{
		if (Markers[index].LocalPosition.y >= MinY)
		{
			return IsMarkerAboveTerrain(index, tree);
		}
		return false;
	}

	private static void RememberMarker(int[] recentIndices, int index)
	{
		int num = Array.IndexOf(recentIndices, index);
		for (int num2 = ((num >= 0) ? num : (recentIndices.Length - 1)); num2 > 0; num2--)
		{
			recentIndices[num2] = recentIndices[num2 - 1];
		}
		recentIndices[0] = index;
	}

	public bool TryGetNearbyPoint(Vector3 fromWorldPos, TreeEntity hitEntity, int[] recentIndices, out Vector3 point, out Vector3 normal)
	{
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		int num = Markers.Length;
		Transform transform = ((Component)hitEntity).transform;
		int num2 = recentIndices[0];
		if (num2 != -1 && ProcessAngleChecks)
		{
			for (int i = 1; i <= num; i++)
			{
				int num3 = (num2 + i) % num;
				if (IsMarkerAboveTerrain(num3, transform))
				{
					RememberMarker(recentIndices, num3);
					point = Markers[num3].LocalPosition;
					normal = Markers[num3].LocalNormal;
					return true;
				}
			}
			point = default;
			normal = default;
			return false;
		}
		int num4 = Random.Range(0, num);
		Vector3 val = transform.InverseTransformPoint(fromWorldPos);
		float num5 = float.MaxValue;
		int num6 = -1;
		for (int j = 0; j < num; j++)
		{
			int num7 = (num4 + j) % num;
			if (Array.IndexOf(recentIndices, num7) < 0 && IsValidMarker(num7, transform))
			{
				Vector3 val2 = Markers[num7].LocalPosition;
				val2.y = Mathf.Lerp(val2.y, val.y, 0.5f);
				Vector3 val3 = val2 - val;
				float sqrMagnitude = val3.sqrMagnitude;
				sqrMagnitude *= Random.Range(0.95f, 1.05f);
				if (sqrMagnitude < num5)
				{
					num5 = sqrMagnitude;
					num6 = num7;
				}
			}
		}
		int num8 = recentIndices.Length - 1;
		while (num6 == -1 && num8 >= 0)
		{
			int num9 = recentIndices[num8];
			if (num9 != -1 && IsValidMarker(num9, transform))
			{
				num6 = num9;
			}
			num8--;
		}
		if (num6 > -1)
		{
			RememberMarker(recentIndices, num6);
			point = Markers[num6].LocalPosition;
			normal = Markers[num6].LocalNormal;
			return true;
		}
		point = default;
		normal = default;
		return false;
	}

	public bool TryGetClosestPoint(Vector3 hitWorldPos, TreeEntity hitEntity, out Vector3 closestPoint, out Vector3 normal)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		int num = Markers.Length;
		int num2 = Random.Range(0, num);
		Transform transform = ((Component)hitEntity).transform;
		float num3 = float.MaxValue;
		int num4 = -1;
		Vector3 val = transform.InverseTransformPoint(hitWorldPos);
		for (int i = 0; i < num; i++)
		{
			int num5 = (num2 + i) % num;
			if (IsValidMarker(num5, transform))
			{
				Vector3 val2 = Markers[num5].LocalPosition - val;
				float sqrMagnitude = val2.sqrMagnitude;
				if (sqrMagnitude < num3)
				{
					num3 = sqrMagnitude;
					num4 = num5;
				}
			}
		}
		if (num4 > -1)
		{
			normal = Markers[num4].LocalNormal;
			closestPoint = Markers[num4].LocalPosition;
			return true;
		}
		closestPoint = default;
		normal = default;
		return false;
	}

	public TreeMarkerData()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
	}
}
