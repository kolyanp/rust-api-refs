using System;
using System.Collections.Generic;
using Facepunch;
using Network;
using ProtoBuf;
using UnityEngine;

namespace CompanionServer.Cameras;

public static class CameraTrees
{
	private struct Entry
	{
		public uint PrefabId;

		public Vector3 Position;

		public float Yaw;

		public float Scale;
	}

	public class Viewer
	{
		internal readonly Dictionary<int, uint> Known = new Dictionary<int, uint>();

		internal uint Generation;

		internal bool Announce;

		internal double NextCheck;

		public Viewer()
		{
			StartOver();
		}

		public void StartOver()
		{
			Known.Clear();
			Generation = ++_lastGeneration;
			Announce = true;
			NextCheck = 0.0;
		}
	}

	private sealed class CellDistanceComparer : IComparer<int>
	{
		public float Cx;

		public float Cz;

		public int Grid;

		public int Compare(int a, int b)
		{
			return CellDistance(a, Cx, Cz, Grid).CompareTo(CellDistance(b, Cx, Cz, Grid));
		}
	}

	public const int BytesPerTree = 9;

	private const int MaxBytes = 49152;

	private const double CheckInterval = 1.0;

	private const float HeightOffset = -500f;

	private const float HeightRange = 1000f;

	private const float MaxScale = 4f;

	private static uint[] _versions = Array.Empty<uint>();

	private static uint _lastVersion = 1u;

	private static uint _builtVersion = 1u;

	private static uint _lastGeneration = (uint)new Random().Next();

	private static readonly Dictionary<int, Cell> _packed = new Dictionary<int, Cell>();

	private static readonly List<int> _order = new List<int>();

	private static readonly Dictionary<uint, Vector3> _prefabSizes = new Dictionary<uint, Vector3>();

	private static readonly List<Connection> _single = new List<Connection>(1);

	private static readonly HashSet<BushEntity> _bushes = new HashSet<BushEntity>();

	private static List<BushEntity>[] _bushCells;

	private static readonly List<Entry> _entries = new List<Entry>();

	private static readonly CellDistanceComparer _byDistance = new CellDistanceComparer();

	public static void Reset()
	{
		foreach (Cell value in _packed.Values)
		{
			value.Dispose();
		}
		_packed.Clear();
		_versions = Array.Empty<uint>();
		_builtVersion = ++_lastVersion;
		_bushCells = null;
	}

	public static void OnBushSpawned(BushEntity bush)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		if (bush.net != null && (bush.net.group == null || !bush.net.group.restricted) && _bushes.Add(bush) && _bushCells != null)
		{
			int num = CellOf(bush.ServerWorldPosition);
			List<BushEntity>[] bushCells = _bushCells;
			int num2 = num;
			(bushCells[num2] ?? (bushCells[num2] = new List<BushEntity>())).Add(bush);
			OnCellChanged(num);
		}
	}

	public static void OnBushDestroyed(BushEntity bush)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		if (_bushes.Remove(bush) && _bushCells != null)
		{
			int num = CellOf(bush.ServerWorldPosition);
			List<BushEntity> obj = _bushCells[num];
			if (obj != null && obj.Remove(bush))
			{
				OnCellChanged(num);
			}
		}
	}

	private static int CellOf(Vector3 position)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		float num = TreeManager.CellSize;
		float num2 = (float)World.Size / 2f;
		int gridSize = TreeManager.server.GridSize;
		int num3 = Mathf.Clamp((int)(Mathf.Clamp(position.x + num2, 0f, (float)(World.Size - 1)) / num), 0, gridSize - 1);
		return Mathf.Clamp((int)(Mathf.Clamp(position.z + num2, 0f, (float)(World.Size - 1)) / num), 0, gridSize - 1) * gridSize + num3;
	}

	private static List<BushEntity> BushesIn(int index)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (_bushCells == null)
		{
			int gridSize = TreeManager.server.GridSize;
			_bushCells = new List<BushEntity>[gridSize * gridSize];
			foreach (BushEntity bush in _bushes)
			{
				if (bush.IsValid())
				{
					int num = CellOf(bush.ServerWorldPosition);
					List<BushEntity>[] bushCells = _bushCells;
					int num2 = num;
					(bushCells[num2] ?? (bushCells[num2] = new List<BushEntity>())).Add(bush);
				}
			}
		}
		return _bushCells[index];
	}

	public static void OnCellChanged(int index)
	{
		if (index >= _versions.Length)
		{
			uint[] array = new uint[Math.Max(index + 1, ((Object)(object)TreeManager.server != (Object)null) ? (TreeManager.server.GridSize * TreeManager.server.GridSize) : 0)];
			Array.Copy(_versions, array, _versions.Length);
			_versions = array;
		}
		_versions[index] = ++_lastVersion;
		if (_packed.Remove(index, out var value))
		{
			value.Dispose();
		}
	}

	public static uint Version(int index)
	{
		if (index >= _versions.Length || _versions[index] == 0)
		{
			return _builtVersion;
		}
		return _versions[index];
	}

	public static List<int> CellsNear(Vector3 position, float radius)
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		_order.Clear();
		TreeManager server = TreeManager.server;
		if ((Object)(object)server == (Object)null || server.treesGrid == null || radius <= 0f)
		{
			return _order;
		}
		float num = TreeManager.CellSize;
		int gridSize = server.GridSize;
		float num2 = (float)World.Size / 2f;
		float num3 = (position.x + num2) / num;
		float num4 = (position.z + num2) / num;
		int num5 = Mathf.CeilToInt(radius / num);
		int num6 = Mathf.Max(0, Mathf.FloorToInt(num3) - num5);
		int num7 = Mathf.Min(gridSize - 1, Mathf.FloorToInt(num3) + num5);
		int num8 = Mathf.Max(0, Mathf.FloorToInt(num4) - num5);
		int num9 = Mathf.Min(gridSize - 1, Mathf.FloorToInt(num4) + num5);
		for (int i = num8; i <= num9; i++)
		{
			for (int j = num6; j <= num7; j++)
			{
				if (CellWithin(j, i, num3, num4, num, radius))
				{
					_order.Add(i * gridSize + j);
				}
			}
		}
		_byDistance.Cx = num3;
		_byDistance.Cz = num4;
		_byDistance.Grid = gridSize;
		_order.Sort(_byDistance);
		return _order;
	}

	public static void SendToViewers(List<Connection> viewers, Vector3 camera)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		Listener listener = Server.Listener;
		if (listener == null || (Object)(object)TreeManager.server == (Object)null || CameraRenderer.treeRadius <= 0f)
		{
			return;
		}
		double realtimeSinceStartup = TimeEx.realtimeSinceStartup;
		foreach (Connection viewer in viewers)
		{
			Viewer treeCells = viewer.TreeCells;
			if (realtimeSinceStartup >= treeCells.NextCheck)
			{
				bool flag = SendTo(listener, viewer, treeCells, camera);
				treeCells.NextCheck = (flag ? 0.0 : (realtimeSinceStartup + 1.0));
			}
		}
	}

	private static bool SendTo(Listener listener, Connection connection, Viewer viewer, Vector3 camera)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		AppTreeCells cells = (viewer.Announce ? NewCells(viewer) : null);
		viewer.Announce = false;
		Forget(viewer, camera, ref cells);
		int num = 0;
		bool result = false;
		foreach (int item in CellsNear(camera, CameraRenderer.treeRadius))
		{
			uint num2 = Version(item);
			bool flag = viewer.Known.TryGetValue(item, out var value);
			if (flag && value == num2)
			{
				continue;
			}
			Cell val = Packed(item);
			int num3 = val.trees?.Length ?? 0;
			if (flag || num3 != 0)
			{
				if (num > 0 && num + num3 > 49152)
				{
					result = true;
					break;
				}
				if (cells == null)
				{
					cells = NewCells(viewer);
				}
				num += num3;
				cells.cells.Add(val.Copy());
				viewer.Known[item] = num2;
			}
		}
		if (cells != null)
		{
			AppBroadcast val2 = Pool.Get<AppBroadcast>();
			try
			{
				val2.cameraTrees = cells;
				_single.Clear();
				_single.Add(connection);
				listener.BroadcastTo(_single, val2);
				_single.Clear();
			}
			finally
			{
				((IDisposable)val2)?.Dispose();
			}
		}
		return result;
	}

	private static void Forget(Viewer viewer, Vector3 camera, ref AppTreeCells cells)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		float num = TreeManager.CellSize;
		float num2 = (float)World.Size / 2f;
		float num3 = CameraRenderer.treeRadius * 1.5f / num + 1f;
		float cx = (camera.x + num2) / num;
		float cz = (camera.z + num2) / num;
		foreach (int key in viewer.Known.Keys)
		{
			if (CellDistance(key, cx, cz, TreeManager.server.GridSize) > num3 * num3)
			{
				if (cells == null)
				{
					cells = NewCells(viewer);
				}
				cells.dropped.Add((uint)key);
			}
		}
		if (cells == null)
		{
			return;
		}
		foreach (uint item in cells.dropped)
		{
			viewer.Known.Remove((int)item);
		}
	}

	private static AppTreeCells NewCells(Viewer viewer)
	{
		AppTreeCells val = Pool.Get<AppTreeCells>();
		val.cells = Pool.Get<List<Cell>>();
		val.dropped = Pool.Get<List<uint>>();
		val.cellSize = TreeManager.CellSize;
		val.gridSize = TreeManager.server.GridSize;
		val.radius = CameraRenderer.treeRadius;
		val.generation = viewer.Generation;
		return val;
	}

	public static bool IsSent(BaseEntity tree, Vector3 camera, float radius)
	{
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		TreeManager server = TreeManager.server;
		if ((Object)(object)server == (Object)null || server.treesGrid == null || radius <= 0f || !TreeManager.entities.Contains(tree))
		{
			return false;
		}
		float num = TreeManager.CellSize;
		float num2 = (float)World.Size / 2f;
		Vector3 serverWorldPosition = tree.ServerWorldPosition;
		int x = (int)(Mathf.Clamp(serverWorldPosition.x + num2, 0f, (float)(World.Size - 1)) / num);
		int z = (int)(Mathf.Clamp(serverWorldPosition.z + num2, 0f, (float)(World.Size - 1)) / num);
		return CellWithin(x, z, (camera.x + num2) / num, (camera.z + num2) / num, num, radius);
	}

	private static bool CellWithin(int x, int z, float cx, float cz, float size, float radius)
	{
		float num = Mathf.Max(0f, Mathf.Max((float)x - cx, cx - (float)(x + 1))) * size;
		float num2 = Mathf.Max(0f, Mathf.Max((float)z - cz, cz - (float)(z + 1))) * size;
		return num * num + num2 * num2 <= radius * radius;
	}

	private static float CellDistance(int index, float cx, float cz, int grid)
	{
		float num = (float)(index % grid) + 0.5f - cx;
		float num2 = (float)(index / grid) + 0.5f - cz;
		return num * num + num2 * num2;
	}

	public static Cell Packed(int index)
	{
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0297: Unknown result type (might be due to invalid IL or missing references)
		//IL_030b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0322: Unknown result type (might be due to invalid IL or missing references)
		//IL_0339: Unknown result type (might be due to invalid IL or missing references)
		if (_packed.TryGetValue(index, out var value))
		{
			return value;
		}
		TreeManager server = TreeManager.server;
		int gridSize = server.GridSize;
		float num = TreeManager.CellSize;
		float num2 = (float)World.Size / 2f;
		float num3 = (float)(index % gridSize) * num - num2;
		float num4 = (float)(index / gridSize) * num - num2;
		Cell val = Pool.Get<Cell>();
		val.index = (uint)index;
		val.version = Version(index);
		val.prefabIds = Pool.Get<List<uint>>();
		val.sizes = Pool.Get<List<Vector3>>();
		_entries.Clear();
		foreach (Tree tree in server.treesGrid[index].TreeList.trees)
		{
			Entry item = new Entry
			{
				PrefabId = tree.prefabId,
				Scale = tree.scale
			};
			if (BaseNetworkable.serverEntities.Find(tree.netId) is BaseEntity baseEntity && baseEntity.IsValid())
			{
				item.Position = ((Component)baseEntity).transform.position;
				item.Yaw = ((Component)baseEntity).transform.eulerAngles.y;
			}
			else
			{
				item.Position = TreeManager.ProtoHalf3ToVec3(tree.position);
			}
			_entries.Add(item);
		}
		List<BushEntity> list = BushesIn(index);
		if (list != null)
		{
			foreach (BushEntity item2 in list)
			{
				if (item2.IsValid())
				{
					Transform transform = ((Component)item2).transform;
					_entries.Add(new Entry
					{
						PrefabId = item2.prefabID,
						Position = transform.position,
						Yaw = transform.eulerAngles.y,
						Scale = transform.lossyScale.y
					});
				}
			}
		}
		byte[] array = new byte[_entries.Count * 9];
		int num5 = 0;
		foreach (Entry entry in _entries)
		{
			int num6 = val.prefabIds.IndexOf(entry.PrefabId);
			if (num6 < 0)
			{
				if (val.prefabIds.Count == 256)
				{
					continue;
				}
				num6 = val.prefabIds.Count;
				val.prefabIds.Add(entry.PrefabId);
				val.sizes.Add(PrefabSize(entry.PrefabId));
			}
			Vector3 position = entry.Position;
			float num7 = (position.x - num3) / num;
			float num8 = (position.z - num4) / num;
			if (!(num7 < -0.01f) && !(num7 > 1.01f) && !(num8 < -0.01f) && !(num8 > 1.01f))
			{
				int num9 = num5 * 9;
				array[num9] = (byte)num6;
				WriteUShort(array, num9 + 1, (position.x - num3) / num);
				WriteUShort(array, num9 + 3, (position.z - num4) / num);
				WriteUShort(array, num9 + 5, (position.y - -500f) / 1000f);
				array[num9 + 7] = (byte)(Mathf.RoundToInt(Mathf.Repeat(entry.Yaw, 360f) / 360f * 256f) & 0xFF);
				array[num9 + 8] = (byte)Mathf.Clamp(Mathf.RoundToInt(entry.Scale / 4f * 255f), 0, 255);
				num5++;
			}
		}
		_entries.Clear();
		if (num5 * 9 < array.Length)
		{
			Array.Resize(ref array, num5 * 9);
		}
		val.trees = array;
		_packed[index] = val;
		return val;
	}

	private static Vector3 PrefabSize(uint prefabId)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if (!_prefabSizes.TryGetValue(prefabId, out var value))
		{
			GameObject val = GameManager.server.FindPrefab(prefabId);
			BaseEntity baseEntity = default;
			value = (((Object)(object)val != (Object)null && val.TryGetComponent<BaseEntity>(ref baseEntity)) ? baseEntity.bounds.size : Vector3.zero);
			_prefabSizes[prefabId] = value;
		}
		return value;
	}

	private static void WriteUShort(byte[] bytes, int offset, float unit)
	{
		ushort num = (ushort)Mathf.Clamp(Mathf.RoundToInt(unit * 65535f), 0, 65535);
		bytes[offset] = (byte)num;
		bytes[offset + 1] = (byte)(num >> 8);
	}
}
