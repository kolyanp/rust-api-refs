using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

public class GenerateRailLift : ProceduralComponent
{
	private class RailLift
	{
		public PathList Rail;

		public float[] Distances;

		public float[] Lift;

		public Vector2 Min;

		public Vector2 Max;

		public readonly List<Vector4> Samples = new List<Vector4>();

		public readonly List<Vector2> Needs = new List<Vector2>();

		public readonly List<Vector2> Caps = new List<Vector2>();

		public bool Filled;
	}

	private struct Pair
	{
		public RailLift A;

		public int IndexA;

		public RailLift B;

		public float DistanceB;
	}

	private class Region
	{
		public int MinX;

		public int MinZ;

		public int MaxX;

		public int MaxZ;
	}

	public const float Clearance = 0.1f;

	public const float MaxGrade = 0.02f;

	public const float SampleStep = 1f;

	public const float PlateauDistance = 7.5f;

	public const float EmbankmentFade = 0.25f;

	public const float RiverFade = 0.125f;

	public const int CouplingIterations = 64;

	public const float SleeperZone = 1.5f;

	public const float CapFade = 2f;

	public const float FillSlope = 1f;

	public const float FillMargin = 0.5f;

	public override void Process(uint seed)
	{
		List<PathList> rails = TerrainMeta.Path.Rails;
		List<RailLift> list = new List<RailLift>(rails.Count);
		bool flag = false;
		foreach (PathList item in rails)
		{
			RailLift railLift = CreateLift(item);
			flag |= railLift.Needs.Count > 0;
			list.Add(railLift);
		}
		if (flag)
		{
			LiftRails(list);
		}
		foreach (RailLift item2 in list)
		{
			if (item2.Samples.Count == 0)
			{
				AddSamples(item2);
			}
		}
		FillUnderRails(list);
	}

	private static void LiftRails(List<RailLift> lifts)
	{
		foreach (RailLift lift in lifts)
		{
			Evaluate(lift);
		}
		List<Pair> pairs = FindPairs(lifts);
		HashSet<RailLift> changed = new HashSet<RailLift>();
		for (int i = 0; i < 64; i++)
		{
			if (!CoupleNeighbours(pairs, changed))
			{
				break;
			}
		}
		List<PathList> list = new List<PathList>();
		foreach (RailLift lift2 in lifts)
		{
			ApplyLift(lift2);
			AddRuns(lift2, list);
		}
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		List<Region> list2 = new List<Region>(list.Count);
		foreach (PathList item in list)
		{
			list2.Add(CreateRegion(item));
		}
		heightMap.Push();
		RaiseEmbankments(list);
		foreach (RailLift lift3 in lifts)
		{
			AddSamples(lift3);
		}
		foreach (Region item2 in list2)
		{
			ClampToBeds(item2, lifts);
		}
		heightMap.Pop();
	}

	private static void FillUnderRails(List<RailLift> lifts)
	{
		List<PathList> list = new List<PathList>();
		foreach (RailLift lift in lifts)
		{
			AddFills(lift, list);
		}
		if (list.Count == 0)
		{
			return;
		}
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		List<Region> list2 = new List<Region>(list.Count);
		foreach (PathList item in list)
		{
			list2.Add(CreateRegion(item));
		}
		heightMap.Push();
		RaiseEmbankments(list);
		foreach (Region item2 in list2)
		{
			ClampToSlopes(item2, lifts);
		}
		heightMap.Pop();
	}

	private static void RaiseEmbankments(List<PathList> runs)
	{
		foreach (PathList run in runs)
		{
			run.AdjustTerrainHeight((float xn, float zn) => 1f, (float xn, float zn) => Mathf.Lerp(0.125f, 0.25f, GenerateRailTerrain.AdjustTerrainFade(xn, zn)), scaleWidthWithLength: false, raiseOnly: true);
		}
	}

	private static void AddFills(RailLift lift, List<PathList> fills)
	{
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		PathList rail = lift.Rail;
		PathInterpolator path = rail.Path;
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		float num = rail.Width * 0.5f;
		float num2 = num - rail.InnerPadding;
		float num3 = path.Length / (float)(path.Points.Length - 1);
		bool flag = false;
		int first = 0;
		int num4 = 0;
		for (float num5 = 0f; num5 <= path.Length; num5++)
		{
			Vector3 point = GetPoint(rail, num5);
			if ((TerrainMeta.TopologyMap.GetTopology(point) & 0x400) != 0)
			{
				continue;
			}
			Vector3 val = Vector3.Cross(Vector3.up, path.GetTangent(num5));
			Vector3 normalized = val.normalized;
			float num6 = Mathf.Min(heightMap.GetHeight(point - normalized * num), heightMap.GetHeight(point + normalized * num));
			float num7 = Mathf.Min(heightMap.GetHeight(point - normalized * num2), heightMap.GetHeight(point + normalized * num2));
			if (point.y - Mathf.Min(num6, num7) <= 0.1f)
			{
				continue;
			}
			int num8 = Mathf.FloorToInt(num5 / num3) - 1;
			int num9 = Mathf.CeilToInt(num5 / num3) + 1;
			if (flag && num8 <= num4 + 1)
			{
				num4 = Mathf.Max(num4, num9);
				continue;
			}
			if (flag)
			{
				AddFill(lift, first, num4, fills);
			}
			flag = true;
			first = num8;
			num4 = num9;
		}
		if (flag)
		{
			AddFill(lift, first, num4, fills);
		}
	}

	private static void AddFill(RailLift lift, int first, int last, List<PathList> fills)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] points = lift.Rail.Path.Points;
		List<int> list = new List<int>();
		for (int i = first; i <= last; i++)
		{
			int num = WrapIndex(lift, i);
			if (num >= 0)
			{
				if ((TerrainMeta.TopologyMap.GetTopology(points[num]) & 0x400) != 0)
				{
					AddFillRun(lift, list, fills);
				}
				else
				{
					list.Add(num);
				}
			}
		}
		AddFillRun(lift, list, fills);
	}

	private static void AddFillRun(RailLift lift, List<int> indices, List<PathList> fills)
	{
		if (indices.Count >= 2)
		{
			fills.Add(CreateRun(lift.Rail, indices));
			lift.Filled = true;
		}
		indices.Clear();
	}

	private static RailLift CreateLift(PathList rail)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		PathInterpolator path = rail.Path;
		Vector3[] points = path.Points;
		RailLift railLift = new RailLift
		{
			Rail = rail,
			Distances = new float[points.Length],
			Lift = new float[points.Length]
		};
		railLift.Min = new Vector2(float.MaxValue, float.MaxValue);
		railLift.Max = new Vector2(float.MinValue, float.MinValue);
		for (int i = 0; i < points.Length; i++)
		{
			railLift.Distances[i] = path.Length * (float)i / (float)(points.Length - 1);
			railLift.Min = Vector2.Min(railLift.Min, new Vector2(points[i].x, points[i].z));
			railLift.Max = Vector2.Max(railLift.Max, new Vector2(points[i].x, points[i].z));
			if ((TerrainMeta.TopologyMap.GetTopology(points[i]) & 0x400) != 0)
			{
				railLift.Caps.Add(new Vector2(railLift.Distances[i], 0f));
			}
		}
		if (rail.Start)
		{
			railLift.Caps.Add(Vector2.zero);
		}
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		float num = rail.Width * 0.5f;
		for (float num2 = 0f; num2 <= path.Length; num2++)
		{
			Vector3 point = GetPoint(rail, num2);
			Vector3 val = Vector3.Cross(Vector3.up, path.GetTangent(num2));
			Vector3 val2 = val.normalized * num;
			float num3 = Mathf.Max(heightMap.GetHeight(point), Mathf.Max(heightMap.GetHeight(point - val2), heightMap.GetHeight(point + val2))) - point.y;
			if (num3 > 0.1f)
			{
				railLift.Needs.Add(new Vector2(num2, num3));
			}
		}
		return railLift;
	}

	private static void Evaluate(RailLift lift)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		float[] lift2 = lift.Lift;
		float num = lift.Rail.Path.Length / (float)(lift2.Length - 1);
		float num2 = 0f;
		for (int i = 0; i < lift2.Length; i++)
		{
			lift2[i] = 0f;
		}
		foreach (Vector2 need in lift.Needs)
		{
			float num3 = 7.5f + 1.5f * need.y / 0.02f;
			int num4 = Mathf.CeilToInt((need.x + num3) / num);
			for (int j = Mathf.FloorToInt((need.x - num3) / num); j <= num4; j++)
			{
				int num5 = WrapIndex(lift, j);
				if (num5 >= 0)
				{
					float num6 = Mathf.InverseLerp(num3, 7.5f, PathDistance(lift.Rail, lift.Distances[num5], need.x));
					lift2[num5] = Mathf.Max(lift2[num5], need.y * Mathf.SmoothStep(0f, 1f, num6));
				}
			}
			num2 = Mathf.Max(num2, need.y);
		}
		foreach (Vector2 cap in lift.Caps)
		{
			if (cap.y >= num2)
			{
				continue;
			}
			float num7 = (num2 - cap.y) / 0.02f;
			int num8 = Mathf.CeilToInt((cap.x + num7) / num);
			for (int k = Mathf.FloorToInt((cap.x - num7) / num); k <= num8; k++)
			{
				int num9 = WrapIndex(lift, k);
				if (num9 >= 0)
				{
					lift2[num9] = Mathf.Min(lift2[num9], cap.y + 0.02f * PathDistance(lift.Rail, lift.Distances[num9], cap.x));
				}
			}
		}
		if (lift.Rail.Path.Circular)
		{
			lift2[^1] = lift2[0];
		}
	}

	private static int WrapIndex(RailLift lift, int index)
	{
		int num = lift.Lift.Length;
		if (!lift.Rail.Path.Circular)
		{
			if (index < 0 || index >= num)
			{
				return -1;
			}
			return index;
		}
		return (index % (num - 1) + num - 1) % (num - 1);
	}

	private static float CapAt(RailLift lift, float distance)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		float num = float.MaxValue;
		foreach (Vector2 cap in lift.Caps)
		{
			num = Mathf.Min(num, cap.y + 0.02f * PathDistance(lift.Rail, distance, cap.x));
		}
		return num;
	}

	private static float LiftAt(RailLift lift, float distance)
	{
		float num = distance / lift.Rail.Path.Length * (float)(lift.Lift.Length - 1);
		int num2 = Mathf.Clamp((int)num, 0, lift.Lift.Length - 2);
		return Mathf.Lerp(lift.Lift[num2], lift.Lift[num2 + 1], num - (float)num2);
	}

	private static List<Pair> FindPairs(List<RailLift> lifts)
	{
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		List<Pair> list = new List<Pair>();
		foreach (RailLift lift in lifts)
		{
			Vector3[] points = lift.Rail.Path.Points;
			foreach (RailLift lift2 in lifts)
			{
				if (lift2 == lift)
				{
					continue;
				}
				float num = BedRadius(lift.Rail) + BedRadius(lift2.Rail);
				if (lift.Max.x < lift2.Min.x - num || lift.Min.x > lift2.Max.x + num || lift.Max.y < lift2.Min.y - num || lift.Min.y > lift2.Max.y + num)
				{
					continue;
				}
				for (int i = 0; i < points.Length; i++)
				{
					if (!(points[i].x < lift2.Min.x - num) && !(points[i].x > lift2.Max.x + num) && !(points[i].z < lift2.Min.y - num) && !(points[i].z > lift2.Max.y + num) && TryGetNearestDistance(lift2, points[i], num, out var distance))
					{
						list.Add(new Pair
						{
							A = lift,
							IndexA = i,
							B = lift2,
							DistanceB = distance
						});
					}
				}
			}
		}
		return list;
	}

	private static bool CoupleNeighbours(List<Pair> pairs, HashSet<RailLift> changed)
	{
		changed.Clear();
		foreach (Pair pair in pairs)
		{
			float num = pair.A.Lift[pair.IndexA];
			float num2 = LiftAt(pair.B, pair.DistanceB);
			if (!(num <= 0f) || !(num2 <= 0f))
			{
				float distance = pair.A.Distances[pair.IndexA];
				float target = Mathf.Min(Mathf.Max(num, num2), Mathf.Min(CapAt(pair.A, distance), CapAt(pair.B, pair.DistanceB)));
				if (MoveTowards(pair.A, distance, num, target))
				{
					changed.Add(pair.A);
				}
				if (MoveTowards(pair.B, pair.DistanceB, num2, target))
				{
					changed.Add(pair.B);
				}
			}
		}
		foreach (RailLift item in changed)
		{
			Evaluate(item);
		}
		return changed.Count > 0;
	}

	private static bool TryGetNearestDistance(RailLift lift, Vector3 position, float maxDistance, out float distance)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] points = lift.Rail.Path.Points;
		float num = maxDistance * maxDistance;
		distance = 0f;
		for (int i = 0; i < points.Length - 1; i++)
		{
			Vector3 val = points[i];
			Vector3 val2 = points[i + 1];
			float num2 = val2.x - val.x;
			float num3 = val2.z - val.z;
			float num4 = num2 * num2 + num3 * num3;
			float num5 = ((num4 > 0f) ? Mathf.Clamp01(((position.x - val.x) * num2 + (position.z - val.z) * num3) / num4) : 0f);
			float num6 = val.x + num2 * num5 - position.x;
			float num7 = val.z + num3 * num5 - position.z;
			float num8 = num6 * num6 + num7 * num7;
			if (!(num8 > num))
			{
				num = num8;
				distance = Mathf.Lerp(lift.Distances[i], lift.Distances[i + 1], num5);
			}
		}
		return num < maxDistance * maxDistance;
	}

	private static bool MoveTowards(RailLift lift, float distance, float current, float target)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		if (current < target - 0.001f)
		{
			lift.Needs.Add(new Vector2(distance, target));
			return true;
		}
		if (current > target + 0.001f)
		{
			foreach (Vector2 cap in lift.Caps)
			{
				if (Mathf.Abs(cap.x - distance) < 0.001f && cap.y <= target + 0.001f)
				{
					return false;
				}
			}
			lift.Caps.Add(new Vector2(distance, target));
			return true;
		}
		return false;
	}

	private static void ApplyLift(RailLift lift)
	{
		Vector3[] points = lift.Rail.Path.Points;
		bool flag = false;
		for (int i = 0; i < points.Length; i++)
		{
			points[i].y += lift.Lift[i];
			flag |= lift.Lift[i] > 0f;
		}
		if (flag)
		{
			lift.Rail.Path.RecalculateTangents();
		}
	}

	private static void AddRuns(RailLift lift, List<PathList> runs)
	{
		Vector3[] points = lift.Rail.Path.Points;
		bool circular = lift.Rail.Path.Circular;
		int num = (circular ? (points.Length - 1) : points.Length);
		int i = 0;
		if (circular)
		{
			for (; i < num && lift.Lift[i] > 0f; i++)
			{
			}
			if (i == num)
			{
				i = 0;
			}
		}
		List<int> list = new List<int>();
		for (int j = 0; j <= num; j++)
		{
			int num2 = (i + j) % num;
			if (j < num && lift.Lift[num2] > 0f)
			{
				if (list.Count == 0 && (circular || num2 > 0))
				{
					list.Add((num2 - 1 + num) % num);
				}
				list.Add(num2);
			}
			else if (list.Count > 0)
			{
				if (circular || num2 > list[list.Count - 1])
				{
					list.Add(num2);
				}
				if (list.Count >= 2)
				{
					runs.Add(CreateRun(lift.Rail, list));
				}
				list.Clear();
			}
		}
	}

	private static PathList CreateRun(PathList rail, List<int> runIndices)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] points = rail.Path.Points;
		Vector3[] array = new Vector3[runIndices.Count];
		for (int i = 0; i < runIndices.Count; i++)
		{
			array[i] = points[runIndices[i]];
		}
		PathList pathList = new PathList(rail.Name, array);
		pathList.Spline = rail.Spline;
		pathList.Width = rail.Width;
		pathList.InnerPadding = rail.InnerPadding;
		pathList.OuterPadding = rail.OuterPadding;
		pathList.InnerFade = rail.InnerFade;
		pathList.OuterFade = rail.OuterFade;
		pathList.RandomScale = rail.RandomScale;
		pathList.TerrainOffset = rail.TerrainOffset;
		pathList.Path.RecalculateTangents();
		return pathList;
	}

	private static Region CreateRegion(PathList run)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		float num = run.Width + run.OuterPadding + run.OuterFade * 0.25f;
		Vector2 val = new Vector2(float.MaxValue, float.MaxValue);
		Vector2 val2 = new Vector2(float.MinValue, float.MinValue);
		Vector3[] points = run.Path.Points;
		foreach (Vector3 val3 in points)
		{
			val = Vector2.Min(val, new Vector2(val3.x - num, val3.z - num));
			val2 = Vector2.Max(val2, new Vector2(val3.x + num, val3.z + num));
		}
		return new Region
		{
			MinX = heightMap.Index(TerrainMeta.NormalizeX(val.x)),
			MinZ = heightMap.Index(TerrainMeta.NormalizeZ(val.y)),
			MaxX = heightMap.Index(TerrainMeta.NormalizeX(val2.x)),
			MaxZ = heightMap.Index(TerrainMeta.NormalizeZ(val2.y))
		};
	}

	private static void ClampToBeds(Region region, List<RailLift> lifts)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		NativeArray<short> dst = heightMap.dst;
		int res = heightMap.res;
		List<List<Vector4>> list = new List<List<Vector4>>();
		List<RailLift> list2 = new List<RailLift>();
		CollectBeds(region, lifts, list, list2);
		for (int i = region.MinZ; i <= region.MaxZ; i++)
		{
			for (int j = region.MinX; j <= region.MaxX; j++)
			{
				float height = heightMap.GetHeight01(j, i);
				float num = BitUtility.Short2Float((int)dst[i * res + j]);
				if (num <= height)
				{
					continue;
				}
				Vector3 position = new Vector3(TerrainMeta.DenormalizeX(heightMap.Coordinate(j)), 0f, TerrainMeta.DenormalizeZ(heightMap.Coordinate(i)));
				float num2 = 0f;
				float num3 = 0f;
				float num4 = float.MaxValue;
				float num5 = float.MaxValue;
				float num6 = 0f;
				for (int k = 0; k < list.Count; k++)
				{
					PathList rail = list2[k].Rail;
					float num7 = ClampReach(rail);
					if (TryGetNearest(list[k], position, num7, out var nearest, out var distance))
					{
						float num8 = Mathf.Max(distance - 1.5f, 0f) + 0.01f;
						float num9 = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, num7, distance))) / (num8 * num8);
						num2 += num9;
						num3 += num9 * nearest.w;
						if (!(distance >= num4))
						{
							num4 = distance;
							num5 = BedHeight(rail, nearest.y, distance);
							num6 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BedRadius(rail), BedRadius(rail) + 2f, distance));
						}
					}
				}
				if (!(num2 <= 0f))
				{
					float num10 = TerrainMeta.Position.y + height * TerrainMeta.Size.y + num3 / num2;
					float y = Mathf.Lerp(num10, Mathf.Min(num10, num5), num6);
					float num11 = Mathf.Max(height, Mathf.Min(num, TerrainMeta.NormalizeY(y)));
					if (num11 < num)
					{
						heightMap.SetHeight(j, i, num11);
					}
				}
			}
		}
	}

	private static void ClampToSlopes(Region region, List<RailLift> lifts)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0212: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		NativeArray<short> dst = heightMap.dst;
		int res = heightMap.res;
		List<List<Vector4>> list = new List<List<Vector4>>();
		List<RailLift> list2 = new List<RailLift>();
		CollectBeds(region, lifts, list, list2);
		for (int i = region.MinZ; i <= region.MaxZ; i++)
		{
			for (int j = region.MinX; j <= region.MaxX; j++)
			{
				float height = heightMap.GetHeight01(j, i);
				float num = BitUtility.Short2Float((int)dst[i * res + j]);
				if (num <= height)
				{
					continue;
				}
				Vector3 val = new Vector3(TerrainMeta.DenormalizeX(heightMap.Coordinate(j)), 0f, TerrainMeta.DenormalizeZ(heightMap.Coordinate(i)));
				if ((TerrainMeta.TopologyMap.GetTopology(val) & 0x400) != 0)
				{
					heightMap.SetHeight(j, i, height);
					continue;
				}
				int num2 = -1;
				Vector4 val2 = Vector4.zero;
				float num3 = float.MaxValue;
				for (int k = 0; k < list.Count; k++)
				{
					if (list2[k].Filled && TryGetNearest(list[k], val, ClampReach(list2[k].Rail), out var nearest, out var distance) && !(distance >= num3))
					{
						num2 = k;
						val2 = nearest;
						num3 = distance;
					}
				}
				if (num2 < 0)
				{
					continue;
				}
				float num4 = float.MaxValue;
				for (int l = 0; l < list.Count; l++)
				{
					PathList rail = list2[l].Rail;
					Vector4 nearest2 = val2;
					float distance2 = num3;
					if (l != num2 && !TryGetNearest(list[l], val, ClampReach(rail), out nearest2, out distance2))
					{
						continue;
					}
					float num5 = rail.Width * 0.5f + 0.5f;
					num4 = Mathf.Min(num4, BedHeight(rail, nearest2.y, distance2) + 1f * Mathf.Max(distance2 - num5, 0f));
					if (l != num2)
					{
						float num6 = val2.x - nearest2.x;
						float num7 = val2.z - nearest2.z;
						if (distance2 > num5 && num6 * num6 + num7 * num7 > rail.Width * rail.Width * 0.25f && (val.x - nearest2.x) * num6 + (val.z - nearest2.z) * num7 < 0f)
						{
							num4 = float.MinValue;
							break;
						}
					}
				}
				float num8 = Mathf.Max(height, Mathf.Min(num, TerrainMeta.NormalizeY(num4)));
				if (num8 < num)
				{
					heightMap.SetHeight(j, i, num8);
				}
			}
		}
	}

	private static void CollectBeds(Region region, List<RailLift> lifts, List<List<Vector4>> beds, List<RailLift> bedLifts)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		Vector2 val = new Vector2(TerrainMeta.DenormalizeX(heightMap.Coordinate(region.MinX)), TerrainMeta.DenormalizeZ(heightMap.Coordinate(region.MinZ)));
		Vector2 val2 = new Vector2(TerrainMeta.DenormalizeX(heightMap.Coordinate(region.MaxX)), TerrainMeta.DenormalizeZ(heightMap.Coordinate(region.MaxZ)));
		foreach (RailLift lift in lifts)
		{
			float num = ClampReach(lift.Rail);
			List<Vector4> list = new List<Vector4>();
			foreach (Vector4 sample in lift.Samples)
			{
				if (!(sample.x < val.x - num) && !(sample.x > val2.x + num) && !(sample.z < val.y - num) && !(sample.z > val2.y + num))
				{
					list.Add(sample);
				}
			}
			if (list.Count != 0)
			{
				beds.Add(list);
				bedLifts.Add(lift);
			}
		}
	}

	private static float BedHeight(PathList rail, float height, float distance)
	{
		float num = rail.Width * 0.5f;
		float num2 = Mathf.InverseLerp(num - rail.InnerPadding, num - rail.InnerPadding - rail.InnerFade, distance);
		return height + Mathf.SmoothStep(0f, rail.TerrainOffset, num2);
	}

	private static void AddSamples(RailLift lift)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		for (float num = 0f; num <= lift.Rail.Path.Length; num++)
		{
			Vector3 point = GetPoint(lift.Rail, num);
			lift.Samples.Add(new Vector4(point.x, point.y, point.z, LiftAt(lift, num)));
		}
	}

	private static bool TryGetNearest(List<Vector4> samples, Vector3 position, float radius, out Vector4 nearest, out float distance)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		float num = radius * radius;
		nearest = default;
		foreach (Vector4 sample in samples)
		{
			float num2 = position.x - sample.x;
			float num3 = position.z - sample.z;
			float num4 = num2 * num2 + num3 * num3;
			if (!(num4 > num))
			{
				num = num4;
				nearest = sample;
			}
		}
		distance = Mathf.Sqrt(num);
		return num < radius * radius;
	}

	private static float BedRadius(PathList rail)
	{
		return rail.Width * 0.5f + rail.OuterPadding;
	}

	private static float ClampReach(PathList rail)
	{
		return BedRadius(rail) + rail.OuterFade * 0.25f;
	}

	private static float PathDistance(PathList rail, float a, float b)
	{
		float num = Mathf.Abs(a - b);
		if (!rail.Path.Circular)
		{
			return num;
		}
		return Mathf.Min(num, rail.Path.Length - num);
	}

	private static Vector3 GetPoint(PathList rail, float distance)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		if (!rail.Spline)
		{
			return rail.Path.GetPoint(distance);
		}
		return rail.Path.GetPointCubicHermite(distance);
	}
}
