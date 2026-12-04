using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ConVar;
using ProtoBuf;
using Unity.Collections;
using UnityEngine;

public class SpawnHandler : SingletonComponent<SpawnHandler>, SpawnPopulationBase.ISpawnHandler
{
	private class DebugSpawner : SpawnPopulationBase.ISpawnHandler
	{
		private SpawnHandler handler;

		private List<(Vector3, SpawnPopulationBase.Status)> samples;

		public DebugSpawner(SpawnHandler handler, List<(Vector3, SpawnPopulationBase.Status)> samples)
		{
			this.handler = handler;
			this.samples = samples;
		}

		SpawnPopulationBase.Status SpawnPopulationBase.ISpawnHandler.TrySpawn(SpawnPopulationBase pop, Prefab<Spawnable> prefab, Vector3 pos, Quaternion rot, out GameObject spawned)
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			spawned = null;
			if (!handler.Validate(pop, prefab, pos, rot))
			{
				return SpawnPopulationBase.Status.PrefabRejected;
			}
			if ((Object)(object)((Component)prefab.Component).GetComponent<BaseEntity>() == (Object)null || ((Component)prefab.Component).CompareTag("CannotBeCreated"))
			{
				return SpawnPopulationBase.Status.InvalidEntity;
			}
			return SpawnPopulationBase.Status.Success;
		}

		void SpawnPopulationBase.ISpawnHandler.ReportAttempt(SpawnPopulationBase.Status status, Vector3 pos)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			samples.Add((pos, status));
		}
	}

	public float TickInterval = 60f;

	public int MinSpawnsPerTick = 100;

	public int MaxSpawnsPerTick = 100;

	public LayerMask PlacementMask;

	public LayerMask PlacementCheckMask;

	public float PlacementCheckHeight = 25f;

	public LayerMask RadiusCheckMask;

	public float RadiusCheckDistance = 5f;

	public LayerMask BoundsCheckMask;

	public SpawnFilter CharacterSpawn;

	public float CharacterSpawnCutoff;

	[Tooltip("Player spawns must be within this distance of Oceanside topology, for filters that don't require Oceanside on the spawn itself")]
	public float CharacterSpawnOceansideReach;

	[Tooltip("Player spawns can't be deeper than this below sea level, negative turns the check off")]
	public float CharacterSpawnMaxWaterDepth = -1f;

	[Tooltip("Player spawns stay this far from Monument topology, 0 keeps the 50 m monument bounds check instead")]
	public float CharacterSpawnMonumentGap;

	[Tooltip("Prefab path prefixes whose own Monument topology doesn't push player spawns away")]
	public string[] CharacterSpawnGapExemptPrefabs = new string[0];

	[Tooltip("Arid and Jungle player spawns must be within this distance of a Temperate or Tundra region of at least 0.25 sq km, 0 turns the check off")]
	public float CharacterSpawnOutskirts;

	[Tooltip("A beach's share of player spawns scales with its area to this power: 1 is proportional, 0.5 favours small beaches")]
	public float CharacterSpawnBeachPower = 1f;

	public SpawnPopulationBase[] SpawnPopulations;

	public SpawnDistribution[] SpawnDistributions;

	public SpawnDistribution CharDistribution;

	public ListHashSet<ISpawnGroup> SpawnGroups = new ListHashSet<ISpawnGroup>();

	internal List<SpawnIndividual> SpawnIndividuals = new List<SpawnIndividual>();

	[Header("Scientist Outfits")]
	public PlayerInventoryProperties[] JungleLoadouts;

	[ReadOnly]
	public SpawnPopulationBase[] ConvarSpawnPopulations;

	public Dictionary<SpawnPopulationBase, SpawnDistribution> population2distribution;

	private bool spawnTick;

	public SpawnPopulationBase[] AllSpawnPopulations;

	private bool[] gapExemptTopology;

	private static int PlayerCount
	{
		get
		{
			if (ConVar.Spawn.loot_population_test <= 0)
			{
				return BasePlayer.activePlayerList.Count;
			}
			return ConVar.Spawn.loot_population_test;
		}
	}

	protected void OnEnable()
	{
		AllSpawnPopulations = SpawnPopulations.Concat(ConvarSpawnPopulations).ToArray();
		((MonoBehaviour)this).StartCoroutine(SpawnTick());
		((MonoBehaviour)this).StartCoroutine(SpawnGroupTick());
		((MonoBehaviour)this).StartCoroutine(SpawnIndividualTick());
	}

	public static BasePlayer.SpawnPoint GetSpawnPoint()
	{
		if ((Object)(object)SingletonComponent<SpawnHandler>.Instance == (Object)null || SingletonComponent<SpawnHandler>.Instance.CharDistribution == null)
		{
			return null;
		}
		BasePlayer.SpawnPoint spawnPoint = new BasePlayer.SpawnPoint();
		if (!((WaterSystem.OceanLevel < 0.5f) ? GetSpawnPointStandard(spawnPoint) : FloodedSpawnHandler.GetSpawnPoint(spawnPoint, WaterSystem.OceanLevel + 1f)))
		{
			return null;
		}
		return spawnPoint;
	}

	public static BasePlayer.SpawnPoint GetSpawnPointForTeam(ulong teamId)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		if (teamId == 0L)
		{
			return null;
		}
		RelationshipManager.PlayerTeam playerTeam = RelationshipManager.ServerInstance.FindTeam(teamId);
		if (playerTeam == null)
		{
			return null;
		}
		if (!playerTeam.usePartySpawn)
		{
			return null;
		}
		if (playerTeam.firstSpawnLocation == default(Vector3))
		{
			return null;
		}
		float num = 100000f;
		BasePlayer.SpawnPoint spawnPoint = null;
		for (int i = 0; i < party.maxpartyspawnattempts; i++)
		{
			BasePlayer.SpawnPoint spawnPoint2 = GetSpawnPoint();
			if (spawnPoint2 != null)
			{
				float num2 = Vector3Ex.Distance2D(spawnPoint2.pos, playerTeam.firstSpawnLocation);
				if (num2 < num || spawnPoint == null)
				{
					spawnPoint = spawnPoint2;
					num = num2;
				}
				if (num2 < (float)party.maxpartyspawndistance)
				{
					return spawnPoint2;
				}
			}
		}
		return spawnPoint;
	}

	public static bool IsArctic(Vector3 position)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)TerrainMeta.BiomeMap != (Object)null)
		{
			return TerrainMeta.BiomeMap.GetBiomeMaxType(position) == 8;
		}
		return false;
	}

	private static bool GetSpawnPointStandard(BasePlayer.SpawnPoint spawnPoint)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		bool flag = false;
		Vector3 val = Vector3.zero;
		Quaternion rot = Quaternion.identity;
		for (int i = 0; i < 60; i++)
		{
			if (!SingletonComponent<SpawnHandler>.Instance.CharDistribution.Sample(out spawnPoint.pos, out spawnPoint.rot, alignToNormal: false, 0f, 0.5f, SingletonComponent<SpawnHandler>.Instance.CharacterSpawn, SingletonComponent<SpawnHandler>.Instance.CharacterSpawnCutoff))
			{
				continue;
			}
			bool flag2 = true;
			if ((Object)(object)TerrainMeta.Path != (Object)null && SingletonComponent<SpawnHandler>.Instance.CharacterSpawnMonumentGap <= 0f)
			{
				foreach (MonumentInfo monument in TerrainMeta.Path.Monuments)
				{
					if (monument.Distance(spawnPoint.pos) < 50f)
					{
						flag2 = false;
						break;
					}
				}
			}
			if (flag2 && spawnPoint.pos.y < WaterSystem.OceanLevel - 0.71999997f)
			{
				if (!flag || spawnPoint.pos.y > val.y)
				{
					flag = true;
					val = spawnPoint.pos;
					rot = spawnPoint.rot;
				}
				flag2 = false;
			}
			if (flag2)
			{
				return true;
			}
		}
		if (flag)
		{
			spawnPoint.pos = val;
			spawnPoint.rot = rot;
			return true;
		}
		return false;
	}

	public void CacheGapExemptTopology()
	{
		gapExemptTopology = GetExemptMonumentTopology(CharacterSpawnGapExemptPrefabs);
	}

	public void UpdateDistributions()
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		if (World.Size == 0)
		{
			return;
		}
		SpawnDistributions = new SpawnDistribution[AllSpawnPopulations.Length];
		population2distribution = new Dictionary<SpawnPopulationBase, SpawnDistribution>();
		Vector3 size = TerrainMeta.Size;
		Vector3 position = TerrainMeta.Position;
		int populationRes = Mathf.NextPowerOfTwo((int)((float)World.Size * 0.25f));
		for (int i = 0; i < AllSpawnPopulations.Length; i++)
		{
			SpawnPopulationBase spawnPopulationBase = AllSpawnPopulations[i];
			if (spawnPopulationBase == null)
			{
				Debug.LogError((object)"Spawn handler contains null spawn population.");
				continue;
			}
			byte[] baseMapValues = spawnPopulationBase.GetBaseMapValues(populationRes);
			SpawnDistribution value = (SpawnDistributions[i] = new SpawnDistribution(this, baseMapValues, position, size));
			population2distribution.Add(spawnPopulationBase, value);
		}
		int char_res = Mathf.NextPowerOfTwo((int)((float)World.Size * 0.5f));
		CharDistribution = new SpawnDistribution(this, BuildCharacterSpawnMap(char_res), position, size);
	}

	private byte[] BuildCharacterSpawnMap(int char_res)
	{
		byte[] map = new byte[char_res * char_res];
		SpawnFilter filter = CharacterSpawn;
		float cutoff = CharacterSpawnCutoff;
		Parallel.For(0, char_res, (int z) =>
		{
			for (int i = 0; i < char_res; i++)
			{
				float normX = ((float)i + 0.5f) / (float)char_res;
				float normZ = ((float)z + 0.5f) / (float)char_res;
				float factor = filter.GetFactor(normX, normZ);
				map[z * char_res + i] = (byte)((factor > cutoff) ? (255f * factor) : 0f);
			}
		});
		RemoveLandlockedShores(map, char_res);
		List<int> list = new List<int>();
		for (int num = 0; num < map.Length; num++)
		{
			if (map[num] > 0)
			{
				list.Add(num);
			}
		}
		RemoveCells(map, list, FindCellsAwayFromOceanside(list, char_res, CharacterSpawnOceansideReach));
		RemoveCells(map, list, FindUnderwaterCells(list, char_res, CharacterSpawnMaxWaterDepth));
		RemoveCells(map, list, FindDeepBiomeCells(list, char_res, CharacterSpawnOutskirts));
		RemoveCells(map, list, FindCellsNearMonuments(list, char_res, CharacterSpawnMonumentGap, gapExemptTopology));
		WeightBeaches(map, list, char_res, CharacterSpawnBeachPower);
		return map;
	}

	private static void RemoveLandlockedShores(byte[] map, int res)
	{
		TerrainTopologyMap topology = TerrainMeta.TopologyMap;
		bool[] landlocked = topology.GetNearestOceanLandlockedMask();
		if (landlocked == null)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < map.Length; i++)
		{
			if (flag)
			{
				break;
			}
			flag = map[i] > 0 && !IsLandlocked(i);
		}
		if (!flag)
		{
			return;
		}
		for (int j = 0; j < map.Length; j++)
		{
			if (map[j] > 0 && IsLandlocked(j))
			{
				map[j] = 0;
			}
		}
		bool IsLandlocked(int cell)
		{
			int num = topology.Index(((float)(cell % res) + 0.5f) / (float)res);
			int num2 = topology.Index(((float)(cell / res) + 0.5f) / (float)res);
			return landlocked[num2 * topology.res + num];
		}
	}

	private static void RemoveCells(byte[] map, List<int> cells, List<int> removed)
	{
		if (removed == null || removed.Count == 0 || removed.Count == cells.Count)
		{
			return;
		}
		foreach (int item in removed)
		{
			map[item] = 0;
		}
		cells.RemoveAll((int cell) => map[cell] == 0);
	}

	private static List<int> FindCellsAwayFromOceanside(List<int> cells, int res, float reach)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		if (reach <= 0f)
		{
			return null;
		}
		TerrainTopologyMap topology = TerrainMeta.TopologyMap;
		float radius = reach / (TerrainMeta.Size.x / (float)topology.res);
		TerrainTopologyHierarchy.Query query = topology.GetHierarchyQuery();
		return cells.Where((int cell) => QueryCircle(query, topology, cell, res, radius, 256) == 0).ToList();
	}

	private static int QueryCircle(TerrainTopologyHierarchy.Query query, TerrainMap map, int cell, int res, float radius, int mask)
	{
		int num = map.Index(((float)(cell % res) + 0.5f) / (float)res);
		int num2 = map.Index(((float)(cell / res) + 0.5f) / (float)res);
		int num3 = Mathf.CeilToInt(radius);
		return query.Or(Mathf.Max(num - num3, 0), num, Mathf.Min(num + num3, map.res - 1), Mathf.Max(num2 - num3, 0), num2, Mathf.Min(num2 + num3, map.res - 1), radius * radius, mask, stopOnAny: true);
	}

	private static List<int> FindUnderwaterCells(List<int> cells, int res, float maxDepth)
	{
		if (maxDepth < 0f)
		{
			return null;
		}
		TerrainHeightMap heightMap = TerrainMeta.HeightMap;
		float minHeight = WaterSystem.OceanLevel - maxDepth;
		return cells.Where((int cell) => heightMap.GetHeight(((float)(cell % res) + 0.5f) / (float)res, ((float)(cell / res) + 0.5f) / (float)res) < minHeight).ToList();
	}

	private static List<int> FindDeepBiomeCells(List<int> cells, int res, float outskirts)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		if (outskirts <= 0f)
		{
			return null;
		}
		TerrainBiomeMap biomeMap = TerrainMeta.BiomeMap;
		List<int> list = cells.Where((int cell) => (biomeMap.GetBiomeMaxType(((float)(cell % res) + 0.5f) / (float)res, ((float)(cell / res) + 0.5f) / (float)res) & 0x11) != 0).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		float radius = outskirts / (TerrainMeta.Size.x / (float)biomeMap.res);
		NativeArray<int> val = new NativeArray<int>(GetTemperateRegions(biomeMap), (Allocator)4);
		try
		{
			TerrainTopologyHierarchy terrainTopologyHierarchy = new TerrainTopologyHierarchy(biomeMap.res);
			try
			{
				terrainTopologyHierarchy.Build(val.AsReadOnly());
				TerrainTopologyHierarchy.Query query = terrainTopologyHierarchy.GetQuery(val.AsReadOnly());
				return list.Where((int cell) => QueryCircle(query, biomeMap, cell, res, radius, 1) == 0).ToList();
			}
			finally
			{
				terrainTopologyHierarchy.Dispose();
			}
		}
		finally
		{
			((IDisposable)val/*cast due to constrained. prefix*/).Dispose();
		}
	}

	private static int[] GetTemperateRegions(TerrainBiomeMap biomeMap)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		int res = biomeMap.res;
		bool[] temperate = new bool[res * res];
		Parallel.For(0, res, (int z) =>
		{
			for (int i = 0; i < res; i++)
			{
				temperate[z * res + i] = (biomeMap.GetBiomeMaxType(i, z) & 6) != 0;
			}
		});
		float num = TerrainMeta.Size.x / (float)res * (TerrainMeta.Size.z / (float)res);
		int[] array = new int[res * res];
		bool[] array2 = new bool[res * res];
		List<int> list = new List<int>();
		Queue<int> queue = new Queue<int>();
		for (int num2 = 0; num2 < temperate.Length; num2++)
		{
			if (!temperate[num2] || array2[num2])
			{
				continue;
			}
			list.Clear();
			array2[num2] = true;
			queue.Enqueue(num2);
			while (queue.Count > 0)
			{
				int num3 = queue.Dequeue();
				list.Add(num3);
				int num4 = num3 % res;
				int num5 = num3 / res;
				for (int num6 = Mathf.Max(num5 - 1, 0); num6 <= Mathf.Min(num5 + 1, res - 1); num6++)
				{
					for (int num7 = Mathf.Max(num4 - 1, 0); num7 <= Mathf.Min(num4 + 1, res - 1); num7++)
					{
						int num8 = num6 * res + num7;
						if (temperate[num8] && !array2[num8])
						{
							array2[num8] = true;
							queue.Enqueue(num8);
						}
					}
				}
			}
			if ((float)list.Count * num < 250000f)
			{
				continue;
			}
			foreach (int item in list)
			{
				array[item] = 1;
			}
		}
		return array;
	}

	private static List<int> FindCellsNearMonuments(List<int> cells, int res, float gap, bool[] exemptOnly)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		if (gap <= 0f)
		{
			return null;
		}
		TerrainTopologyMap topology = TerrainMeta.TopologyMap;
		int topologyRes = topology.res;
		float num = TerrainMeta.Size.x / (float)topologyRes;
		float num2 = TerrainMeta.Size.x / (float)res;
		float radius = (gap + num * Mathf.Sqrt(2f) + num2 * Mathf.Sqrt(0.5f)) / num;
		int span = Mathf.CeilToInt(radius);
		TerrainTopologyHierarchy.Query query = topology.GetHierarchyQuery();
		return cells.Where((int cell) =>
		{
			int num3 = topology.Index(((float)(cell % res) + 0.5f) / (float)res);
			int num4 = topology.Index(((float)(cell / res) + 0.5f) / (float)res);
			int num5 = Mathf.Max(num3 - span, 0);
			int num6 = Mathf.Min(num3 + span, topologyRes - 1);
			int num7 = Mathf.Max(num4 - span, 0);
			int num8 = Mathf.Min(num4 + span, topologyRes - 1);
			if (query.Or(num5, num3, num6, num7, num4, num8, radius * radius, 1024, stopOnAny: true) == 0)
			{
				return false;
			}
			if (exemptOnly == null)
			{
				return true;
			}
			for (int i = num7; i <= num8; i++)
			{
				for (int j = num5; j <= num6; j++)
				{
					int num9 = j - num3;
					int num10 = i - num4;
					if (!((float)(num9 * num9 + num10 * num10) > radius * radius) && (topology.GetTopology(j, i) & 0x400) != 0 && !exemptOnly[i * topologyRes + j])
					{
						return true;
					}
				}
			}
			return false;
		}).ToList();
	}

	private static bool[] GetExemptMonumentTopology(string[] exemptPrefabs)
	{
		if (exemptPrefabs == null || exemptPrefabs.Length == 0)
		{
			return null;
		}
		int res = TerrainMeta.TopologyMap.res;
		bool[] array = new bool[res * res];
		bool[] array2 = new bool[res * res];
		List<Rect> exemptAreas = new List<Rect>();
		Dictionary<Monument, TextureData> textures = new Dictionary<Monument, TextureData>();
		bool[] array3 = new bool[2] { true, false };
		foreach (bool flag in array3)
		{
			foreach (PrefabData prefab in World.Serialization.world.prefabs)
			{
				string text = StringPool.Get(prefab.id);
				if (!string.IsNullOrEmpty(text) && IsExempt(text) == flag)
				{
					MarkMonumentTopology(prefab, flag ? array : array2, exemptAreas, flag, textures);
				}
			}
		}
		for (int j = 0; j < array.Length; j++)
		{
			array[j] &= !array2[j];
		}
		return array;
		bool IsExempt(string path)
		{
			return exemptPrefabs.Any((string prefix) => path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
		}
	}

	private static void MarkMonumentTopology(PrefabData prefab, bool[] painted, List<Rect> exemptAreas, bool isExempt, Dictionary<Monument, TextureData> textures)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0207: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_021b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0220: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0231: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0276: Unknown result type (might be due to invalid IL or missing references)
		//IL_0282: Unknown result type (might be due to invalid IL or missing references)
		//IL_0290: Unknown result type (might be due to invalid IL or missing references)
		TerrainTopologyMap topologyMap = TerrainMeta.TopologyMap;
		int res = topologyMap.res;
		Vector3 val = VectorData.op_Implicit(prefab.position);
		Quaternion val2 = VectorData.op_Implicit(prefab.rotation);
		Vector3 val3 = VectorData.op_Implicit(prefab.scale);
		TerrainPlacement[] array = PrefabAttribute.server.FindAll<TerrainPlacement>(prefab.id);
		for (int i = 0; i < array.Length; i++)
		{
			if (!(array[i] is Monument monument) || (monument.TopologyMask & 0x400) == 0 || !monument.topologymap.isValid)
			{
				continue;
			}
			Matrix4x4 localToWorld = Matrix4x4.TRS(val + val2 * Vector3.Scale(monument.worldPosition, val3), val2 * monument.worldRotation, val3);
			Vector3 val4 = localToWorld.MultiplyPoint3x4(monument.offset);
			float num = Mathf.Max(new float[3]
			{
				monument.Radius,
				monument.extents.x,
				monument.extents.z
			}) * Mathf.Max(val3.x, val3.z) * Mathf.Sqrt(2f);
			if (Include(new Rect(val4.x - num, val4.z - num, num * 2f, num * 2f)))
			{
				if (!textures.TryGetValue(monument, out var value))
				{
					value = (textures[monument] = new TextureData(monument.topologymap.Get()));
				}
				monument.ForEachPaintedTexel(localToWorld, value, 1024, (int x, int z) =>
				{
					painted[z * res + x] = true;
				});
			}
		}
		TerrainModifier[] array2 = PrefabAttribute.server.FindAll<TerrainModifier>(prefab.id);
		foreach (TerrainModifier terrainModifier in array2)
		{
			if (!(terrainModifier is TerrainTopologyAdd terrainTopologyAdd) || (terrainTopologyAdd.TopologyType & 0x400) == 0)
			{
				continue;
			}
			Vector3 val5 = val + val2 * Vector3.Scale(terrainModifier.worldPosition, val3);
			float num2 = val3.y * terrainModifier.Radius;
			if (!Include(new Rect(val5.x - num2, val5.z - num2, num2 * 2f, num2 * 2f)))
			{
				continue;
			}
			topologyMap.ApplyFilter(TerrainMeta.NormalizeX(val5.x), TerrainMeta.NormalizeZ(val5.z), num2, val3.y * terrainModifier.Fade, (int x, int z, float lerp) =>
			{
				if (lerp > 0.5f)
				{
					painted[z * res + x] = true;
				}
			});
		}
		bool Include(Rect area)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			if (isExempt)
			{
				exemptAreas.Add(area);
			}
			if (!isExempt)
			{
				return exemptAreas.Any((Rect exemptArea) =>
				{
					//IL_0003: Unknown result type (might be due to invalid IL or missing references)
					return exemptArea.Overlaps(area);
				});
			}
			return true;
		}
	}

	private static void WeightBeaches(byte[] map, List<int> cells, int res, float power)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		if (!(power >= 1f) && cells.Count != 0)
		{
			float num = TerrainMeta.Size.x / (float)res;
			int[] array = GroupCells(cells, res, 25f / num);
			Dictionary<int, int> dictionary = new Dictionary<int, int>();
			int[] array2 = array;
			foreach (int key in array2)
			{
				dictionary[key] = ((!dictionary.TryGetValue(key, out var value)) ? 1 : (value + 1));
			}
			for (int j = 0; j < cells.Count; j++)
			{
				float num2 = Mathf.Max((float)dictionary[array[j]] * num * num, 40f);
				float num3 = Mathf.Pow(40f / num2, 1f - Mathf.Clamp01(power));
				map[cells[j]] = (byte)Mathf.Max(1, Mathf.RoundToInt((float)(int)map[cells[j]] * num3));
			}
		}
	}

	private static int[] GroupCells(List<int> cells, int res, float maxDistance)
	{
		int[] parent = Enumerable.Range(0, cells.Count).ToArray();
		int num = Mathf.Max(1, Mathf.CeilToInt(maxDistance));
		Dictionary<long, List<int>> dictionary = new Dictionary<long, List<int>>();
		for (int i = 0; i < cells.Count; i++)
		{
			long key = Key(cells[i] % res / num, cells[i] / res / num);
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new List<int>());
			}
			value.Add(i);
		}
		foreach (KeyValuePair<long, List<int>> item in dictionary)
		{
			int num2 = (int)(item.Key >> 32);
			int num3 = (int)item.Key;
			for (int j = -1; j <= 1; j++)
			{
				for (int k = -1; k <= 1; k++)
				{
					if (!dictionary.TryGetValue(Key(num2 + k, num3 + j), out var value2))
					{
						continue;
					}
					foreach (int item2 in item.Value)
					{
						foreach (int item3 in value2)
						{
							if (item3 > item2)
							{
								int num4 = cells[item2] % res - cells[item3] % res;
								int num5 = cells[item2] / res - cells[item3] / res;
								if (!((float)(num4 * num4 + num5 * num5) > maxDistance * maxDistance))
								{
									parent[Find(item2)] = Find(item3);
								}
							}
						}
					}
				}
			}
		}
		return Enumerable.Range(0, cells.Count).Select(Find).ToArray();
		int Find(int num6)
		{
			while (parent[num6] != num6)
			{
				num6 = (parent[num6] = parent[parent[num6]]);
			}
			return num6;
		}
		static long Key(int bx, int bz)
		{
			return ((long)bx << 32) | (uint)bz;
		}
	}

	public void FillPopulations()
	{
		if (SpawnDistributions == null)
		{
			return;
		}
		for (int i = 0; i < AllSpawnPopulations.Length; i++)
		{
			if (!(AllSpawnPopulations[i] == null))
			{
				SpawnInitial(AllSpawnPopulations[i], SpawnDistributions[i]);
			}
		}
	}

	public void DeletePopulation(string name)
	{
		SpawnPopulationBase[] allSpawnPopulations = AllSpawnPopulations;
		foreach (SpawnPopulationBase spawnPopulationBase in allSpawnPopulations)
		{
			if (((Object)spawnPopulationBase).name == name)
			{
				spawnPopulationBase.DeleteEntities();
				break;
			}
		}
	}

	public void DeleteAllPopulations()
	{
		SpawnPopulationBase[] allSpawnPopulations = AllSpawnPopulations;
		for (int i = 0; i < allSpawnPopulations.Length; i++)
		{
			allSpawnPopulations[i].DeleteEntities();
		}
	}

	public void FillGroups()
	{
		for (int i = 0; i < SpawnGroups.Count; i++)
		{
			SpawnGroups[i].Fill();
		}
	}

	public void ClearGroups()
	{
		for (int i = 0; i < SpawnGroups.Count; i++)
		{
			SpawnGroups[i].Clear();
		}
	}

	public void ResetGroups()
	{
		ClearGroups();
		Invoke(FillGroups, 0f);
	}

	public void FillIndividuals()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < SpawnIndividuals.Count; i++)
		{
			SpawnIndividual spawnIndividual = SpawnIndividuals[i];
			Spawn(Prefab.Load<Spawnable>(spawnIndividual.PrefabID, (GameManager)null, (PrefabAttribute.Library)null), spawnIndividual.Position, spawnIndividual.Rotation);
		}
	}

	public void InitialSpawn()
	{
		if (ConVar.Spawn.respawn_populations && SpawnDistributions != null)
		{
			for (int i = 0; i < AllSpawnPopulations.Length; i++)
			{
				if (!(AllSpawnPopulations[i] == null))
				{
					SpawnInitial(AllSpawnPopulations[i], SpawnDistributions[i]);
				}
			}
		}
		if (ConVar.Spawn.respawn_groups)
		{
			for (int j = 0; j < SpawnGroups.Count; j++)
			{
				SpawnGroups[j].SpawnInitial();
			}
		}
	}

	public void StartSpawnTick()
	{
		spawnTick = true;
	}

	private IEnumerator SpawnTick()
	{
		while (true)
		{
			yield return CoroutineEx.waitForEndOfFrame;
			if (!spawnTick || !ConVar.Spawn.respawn_populations)
			{
				continue;
			}
			yield return CoroutineEx.waitForSeconds(ConVar.Spawn.tick_populations);
			for (int i = 0; i < AllSpawnPopulations.Length; i++)
			{
				SpawnPopulationBase spawnPopulationBase = AllSpawnPopulations[i];
				if (spawnPopulationBase == null)
				{
					continue;
				}
				SpawnDistribution spawnDistribution = SpawnDistributions[i];
				if (spawnDistribution == null)
				{
					continue;
				}
				try
				{
					if (SpawnDistributions != null)
					{
						SpawnRepeating(spawnPopulationBase, spawnDistribution);
					}
				}
				catch (Exception ex)
				{
					Debug.LogError((object)ex);
				}
				yield return CoroutineEx.waitForEndOfFrame;
			}
		}
	}

	private IEnumerator SpawnGroupTick()
	{
		while (true)
		{
			yield return CoroutineEx.waitForEndOfFrame;
			if (!spawnTick || !ConVar.Spawn.respawn_groups)
			{
				continue;
			}
			yield return CoroutineEx.waitForSeconds(1f);
			for (int i = 0; i < SpawnGroups.Count; i++)
			{
				ISpawnGroup spawnGroup = SpawnGroups[i];
				if (spawnGroup != null)
				{
					try
					{
						spawnGroup.SpawnRepeating();
					}
					catch (Exception ex)
					{
						Debug.LogError((object)ex);
					}
					yield return CoroutineEx.waitForEndOfFrame;
				}
			}
		}
	}

	private IEnumerator SpawnIndividualTick()
	{
		while (true)
		{
			yield return CoroutineEx.waitForEndOfFrame;
			if (!spawnTick || !ConVar.Spawn.respawn_individuals)
			{
				continue;
			}
			yield return CoroutineEx.waitForSeconds(ConVar.Spawn.tick_individuals);
			for (int i = 0; i < SpawnIndividuals.Count; i++)
			{
				SpawnIndividual spawnIndividual = SpawnIndividuals[i];
				try
				{
					Spawn(Prefab.Load<Spawnable>(spawnIndividual.PrefabID, (GameManager)null, (PrefabAttribute.Library)null), spawnIndividual.Position, spawnIndividual.Rotation);
				}
				catch (Exception ex)
				{
					Debug.LogError((object)ex);
				}
				yield return CoroutineEx.waitForEndOfFrame;
			}
		}
	}

	public void SpawnInitial(SpawnPopulationBase population, SpawnDistribution distribution)
	{
		int targetCount = population.GetTargetCount(distribution);
		int count = distribution.Count;
		int numToFill = targetCount - count;
		population.Fill(this, distribution, numToFill, initialSpawn: true);
	}

	public void SpawnRepeating(SpawnPopulationBase population, SpawnDistribution distribution)
	{
		int targetCount = population.GetTargetCount(distribution);
		int count = distribution.Count;
		int num = targetCount - count;
		num = Mathf.RoundToInt((float)num * population.GetCurrentSpawnRate());
		num = Random.Range(Mathf.Min(num, MinSpawnsPerTick), Mathf.Min(num, MaxSpawnsPerTick));
		population.Fill(this, distribution, num, initialSpawn: false);
	}

	public int EstimateMaxPopToSpawn(int toSpawn, SpawnPopulationBase pop)
	{
		toSpawn = Mathf.RoundToInt((float)toSpawn * pop.GetCurrentSpawnRate());
		return Mathf.Min(toSpawn, MaxSpawnsPerTick);
	}

	public bool Validate(SpawnPopulationBase population, Prefab<Spawnable> prefab, Vector3 pos, Quaternion rot)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		if (prefab == null)
		{
			return false;
		}
		if ((Object)(object)prefab.Component == (Object)null)
		{
			Debug.LogError((object)("[Spawn] Missing component 'Spawnable' on " + prefab.Name));
			return false;
		}
		Vector3 scale = Vector3.one;
		DecorComponent[] components = PrefabAttribute.server.FindAll<DecorComponent>(prefab.ID);
		prefab.Object.transform.ApplyDecorComponents(components, ref pos, ref rot, ref scale);
		if (!prefab.ApplyTerrainFilters(pos, rot, scale))
		{
			return false;
		}
		if (!prefab.ApplyWaterChecks(pos, rot, scale))
		{
			return false;
		}
		if (!prefab.ApplyTerrainAnchors(ref pos, rot, scale, TerrainAnchorMode.MinimizeMovement, population.GetSpawnFilter()))
		{
			return false;
		}
		if (!prefab.ApplyTerrainChecks(pos, rot, scale, population.GetSpawnFilter()))
		{
			return false;
		}
		if (!prefab.ApplyEnvironmentVolumeChecks(pos, rot, scale))
		{
			return false;
		}
		if (!prefab.ApplyBoundsChecks(pos, rot, scale, BoundsCheckMask))
		{
			return false;
		}
		if (!prefab.Component.CanSpawnInSafeZone && IsInSafeZone(pos))
		{
			return false;
		}
		return true;
	}

	private static bool IsInSafeZone(Vector3 pos)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		foreach (TriggerSafeZone allSafeZone in TriggerSafeZone.allSafeZones)
		{
			Collider val = allSafeZone?.triggerCollider;
			if ((Object)(object)val == (Object)null)
			{
				continue;
			}
			Bounds bounds = val.bounds;
			if (bounds.Contains(pos))
			{
				Vector3 val2 = val.ClosestPoint(pos) - pos;
				if (val2.sqrMagnitude <= 0.0001f)
				{
					return true;
				}
			}
		}
		return false;
	}

	void SpawnPopulationBase.ISpawnHandler.ReportAttempt(SpawnPopulationBase.Status status, Vector3 pos)
	{
	}

	SpawnPopulationBase.Status SpawnPopulationBase.ISpawnHandler.TrySpawn(SpawnPopulationBase population, Prefab<Spawnable> prefab, Vector3 pos, Quaternion rot, out GameObject spawned)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		spawned = null;
		if (!Validate(population, prefab, pos, rot))
		{
			return SpawnPopulationBase.Status.PrefabRejected;
		}
		if (Global.developer > 1)
		{
			Debug.Log((object)("[Spawn] Spawning " + prefab.Name));
		}
		BaseEntity baseEntity = prefab.SpawnEntity(pos, rot, active: false);
		if ((Object)(object)baseEntity == (Object)null)
		{
			Debug.LogWarning((object)("[Spawn] Couldn't create prefab as entity - " + prefab.Name));
			return SpawnPopulationBase.Status.InvalidEntity;
		}
		Spawnable component = ((Component)baseEntity).GetComponent<Spawnable>();
		if (component.Population != population)
		{
			component.Population = population;
		}
		PoolableEx.AwakeFromInstantiate(((Component)baseEntity).gameObject);
		baseEntity.Spawn();
		spawned = ((Component)baseEntity).gameObject;
		return SpawnPopulationBase.Status.Success;
	}

	private GameObject Spawn(Prefab<Spawnable> prefab, Vector3 pos, Quaternion rot)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		if (!CheckBounds(prefab.Object, pos, rot, Vector3.one))
		{
			return null;
		}
		BaseEntity baseEntity = prefab.SpawnEntity(pos, rot);
		if ((Object)(object)baseEntity == (Object)null)
		{
			Debug.LogWarning((object)("[Spawn] Couldn't create prefab as entity - " + prefab.Name));
			return null;
		}
		baseEntity.Spawn();
		return ((Component)baseEntity).gameObject;
	}

	public bool CheckBounds(GameObject gameObject, Vector3 pos, Quaternion rot, Vector3 scale)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		return CheckBounds(gameObject, pos, rot, scale, BoundsCheckMask);
	}

	public static bool CheckBounds(GameObject gameObject, Vector3 pos, Quaternion rot, Vector3 scale, LayerMask mask)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)gameObject == (Object)null)
		{
			return true;
		}
		if (LayerMask.op_Implicit(mask) != 0)
		{
			BaseEntity component = gameObject.GetComponent<BaseEntity>();
			if ((Object)(object)component != (Object)null && Physics.CheckBox(pos + rot * Vector3.Scale(component.bounds.center, scale), Vector3.Scale(component.bounds.extents, scale), rot, LayerMask.op_Implicit(mask)))
			{
				return false;
			}
		}
		return true;
	}

	public void EnforceLimits(bool forceAll = false)
	{
		if (SpawnDistributions == null)
		{
			return;
		}
		ILookup<SpawnPopulationBase, Spawnable> spawnablesByPopulation = (from x in GetAllPopulations()
			where x.Population != null
			select x).ToLookup((Spawnable x) => x.Population);
		for (int num = 0; num < AllSpawnPopulations.Length; num++)
		{
			if (!(AllSpawnPopulations[num] == null))
			{
				SpawnPopulationBase spawnPopulationBase = AllSpawnPopulations[num];
				SpawnDistribution distribution = SpawnDistributions[num];
				if (forceAll || spawnPopulationBase.EnforcePopulationLimits)
				{
					EnforceLimits(spawnPopulationBase, distribution, spawnablesByPopulation);
				}
			}
		}
	}

	private void EnforceLimits(SpawnPopulationBase population, SpawnDistribution distribution, ILookup<SpawnPopulationBase, Spawnable> spawnablesByPopulation)
	{
		int targetCount = population.GetTargetCount(distribution);
		Spawnable[] array = spawnablesByPopulation[population].Where((Spawnable x) => (Object)(object)x != (Object)null && ((Component)x).gameObject.activeInHierarchy).ToArray();
		if (array.Length <= targetCount)
		{
			return;
		}
		Debug.Log((object)(((object)population)?.ToString() + " has " + array.Length + " objects, but max allowed is " + targetCount));
		int count = array.Length - targetCount;
		Debug.Log((object)(" - deleting " + count + " objects"));
		foreach (Spawnable item in array.Take(count))
		{
			BaseEntity baseEntity = GameObjectEx.ToBaseEntity(((Component)item).gameObject);
			if (baseEntity.IsValid())
			{
				baseEntity.Kill();
			}
			else
			{
				GameManager.Destroy(((Component)item).gameObject);
			}
		}
	}

	public Spawnable[] FindAll(SpawnPopulationBase population)
	{
		return (from x in GetAllPopulations()
			where x.Population == population
			select x).ToArray();
	}

	private IEnumerable<Spawnable> GetAllPopulations()
	{
		return from x in Object.FindObjectsByType<Spawnable>((FindObjectsSortMode)0)
			where ((Component)x).gameObject.activeInHierarchy
			select x;
	}

	public void AddRespawn(SpawnIndividual individual)
	{
		SpawnIndividuals.Add(individual);
	}

	public void AddInstance(Spawnable spawnable)
	{
		if (spawnable.Population != null)
		{
			spawnable.Population.AddInstance(spawnable);
			if (!population2distribution.TryGetValue(spawnable.Population, out var value))
			{
				Debug.LogWarning((object)("[SpawnHandler] trying to add instance to invalid population: " + (object)spawnable.Population));
			}
			else
			{
				value.AddInstance(spawnable);
			}
		}
	}

	public void RemoveInstance(Spawnable spawnable)
	{
		if (spawnable.Population != null)
		{
			spawnable.Population.RemoveInstance(spawnable);
			if (!population2distribution.TryGetValue(spawnable.Population, out var value))
			{
				Debug.LogWarning((object)("[SpawnHandler] trying to remove instance from invalid population: " + (object)spawnable.Population));
			}
			else
			{
				value.RemoveInstance(spawnable);
			}
		}
	}

	public static float PlayerFraction()
	{
		float num = Mathf.Max(Server.maxplayers, 1);
		if (ConVar.Spawn.population_cap_rate > 0 && Server.maxplayers > ConVar.Spawn.population_cap_rate)
		{
			num = ConVar.Spawn.population_cap_rate;
		}
		return Mathf.Clamp01((float)PlayerCount / num);
	}

	public static float PlayerLerp(float min, float max)
	{
		return Mathf.Lerp(min, max, PlayerFraction());
	}

	public static float PlayerExcess()
	{
		float num = Mathf.Max(ConVar.Spawn.player_base, 1f);
		float num2 = PlayerCount;
		if (num2 > (float)ConVar.Spawn.population_cap_rate && ConVar.Spawn.population_cap_rate > 0)
		{
			num2 = ConVar.Spawn.population_cap_rate;
		}
		if (num2 <= num)
		{
			return 0f;
		}
		return (num2 - num) / num;
	}

	public static float PlayerScale(float scalar)
	{
		return Mathf.Max(1f, PlayerExcess() * scalar);
	}

	public void DumpReport(string filename)
	{
		File.AppendAllText(filename, "\r\n\r\nSpawnHandler Report:\r\n\r\n" + GetReport());
	}

	public string GetReport(bool detailed = true, string filter = null)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (AllSpawnPopulations == null)
		{
			stringBuilder.AppendLine("Spawn population array is null.");
		}
		if (SpawnDistributions == null)
		{
			stringBuilder.AppendLine("Spawn distribution array is null.");
		}
		if (AllSpawnPopulations != null && SpawnDistributions != null)
		{
			for (int i = 0; i < AllSpawnPopulations.Length; i++)
			{
				if (AllSpawnPopulations[i] == null)
				{
					continue;
				}
				SpawnPopulationBase spawnPopulationBase = AllSpawnPopulations[i];
				SpawnDistribution spawnDistribution = SpawnDistributions[i];
				if (filter != null && !((Object)spawnPopulationBase).name.Contains(filter))
				{
					continue;
				}
				if (spawnPopulationBase != null)
				{
					spawnPopulationBase.GetReportString(stringBuilder, detailed);
					if (spawnDistribution != null)
					{
						int count = spawnDistribution.Count;
						int targetCount = spawnPopulationBase.GetTargetCount(spawnDistribution);
						stringBuilder.AppendLine("- Population: " + count + "/" + targetCount);
						int toSpawn = targetCount - count;
						toSpawn = EstimateMaxPopToSpawn(toSpawn, spawnPopulationBase);
						toSpawn = spawnPopulationBase.EstimateMaxAttempts(toSpawn);
						stringBuilder.Append("- Max attempts for next tick: ");
						stringBuilder.Append(toSpawn);
						stringBuilder.AppendLine();
						int failedFillsInARow = spawnPopulationBase.FailedFillsInARow;
						if (failedFillsInARow > 0)
						{
							stringBuilder.Append("- Failed to reach target population in a row: ");
							stringBuilder.Append(failedFillsInARow);
							stringBuilder.Append("(Recent average spawns: ");
							stringBuilder.Append(spawnPopulationBase.AvgSpawnCount);
							stringBuilder.AppendLine(")");
						}
					}
					else
					{
						stringBuilder.AppendLine("- Distribution #" + i + " is not set.");
					}
				}
				else
				{
					stringBuilder.AppendLine("Population #" + i + " is not set.");
				}
				stringBuilder.AppendLine();
			}
		}
		return stringBuilder.ToString();
	}

	public void GenerateDebugMaps(string name, int simCount, out int spawned, out int attempts)
	{
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_017c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		spawned = 0;
		attempts = 0;
		SpawnPopulationBase spawnPopulationBase = null;
		SpawnDistribution distribution = null;
		for (int i = 0; i < AllSpawnPopulations.Length; i++)
		{
			SpawnPopulationBase spawnPopulationBase2 = AllSpawnPopulations[i];
			if (((Object)spawnPopulationBase2).name == name)
			{
				spawnPopulationBase = spawnPopulationBase2;
				distribution = SpawnDistributions[i];
				break;
			}
		}
		if (spawnPopulationBase == null)
		{
			return;
		}
		int num = Mathf.NextPowerOfTwo((int)((float)World.Size * 0.25f));
		ExportToPNG(spawnPopulationBase.GetBaseMapValues(num), num, (TextureFormat)63, ((Object)spawnPopulationBase).name + ".png");
		byte[] array = new byte[World.Size * World.Size * 3];
		List<(Vector3, SpawnPopulationBase.Status)> list = new List<(Vector3, SpawnPopulationBase.Status)>(simCount);
		DebugSpawner spawnHandler = new DebugSpawner(this, list);
		spawnPopulationBase.SubFill(spawnHandler, distribution, simCount, initialSpawn: false);
		attempts = list.Count;
		foreach (var item3 in list)
		{
			Vector3 item = item3.Item1;
			SpawnPopulationBase.Status item2 = item3.Item2;
			Vector2i val = (Vector2i)(Vector3Ex.XZ2D(item) + new Vector2((float)(World.Size / 2), (float)(World.Size / 2)));
			long num2 = (val.y * World.Size + val.x) * 3;
			Color val2;
			switch (item2)
			{
			case SpawnPopulationBase.Status.Success:
				val2 = Color.green;
				spawned++;
				break;
			case SpawnPopulationBase.Status.InvalidSample:
				val2 = Color.red;
				break;
			case SpawnPopulationBase.Status.PrefabRejected:
				val2 = Color.yellow;
				break;
			case SpawnPopulationBase.Status.PrefabPickFailed:
				val2 = Color.blue;
				break;
			case SpawnPopulationBase.Status.InvalidEntity:
				val2 = Color.cyan;
				break;
			case SpawnPopulationBase.Status.InvalidSpawnPosOverride:
				val2 = new Color(1f, 0.41f, 0f);
				break;
			case SpawnPopulationBase.Status.DensityOverflow:
				val2 = new Color(1f, 0f, 0.91f);
				break;
			default:
				val2 = Color.magenta;
				break;
			}
			array[num2] = (byte)(val2.r * 255f);
			array[num2 + 1] = (byte)(val2.g * 255f);
			array[num2 + 2] = (byte)(val2.b * 255f);
		}
		ExportToPNG(array, (int)World.Size, (TextureFormat)3, ((Object)spawnPopulationBase).name + "-samples.png");
	}

	public int GenerateOreNodeMap(out int inSafeZone)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		int size = (int)World.Size;
		byte[] array = new byte[size * size * 3];
		inSafeZone = 0;
		int num = 0;
		foreach (OreResourceEntity item in BaseNetworkable.serverEntities.OfType<OreResourceEntity>())
		{
			Vector3 position = ((Component)item).transform.position;
			bool flag = IsInSafeZone(position);
			Color val = (flag ? Color.red : Color.green);
			Vector2i val2 = (Vector2i)(Vector3Ex.XZ2D(position) + new Vector2((float)(size / 2), (float)(size / 2)));
			long num2 = (val2.y * size + val2.x) * 3;
			array[num2] = (byte)(val.r * 255f);
			array[num2 + 1] = (byte)(val.g * 255f);
			array[num2 + 2] = (byte)(val.b * 255f);
			num++;
			if (flag)
			{
				inSafeZone++;
			}
		}
		foreach (TriggerSafeZone allSafeZone in TriggerSafeZone.allSafeZones)
		{
			Collider val3 = allSafeZone?.triggerCollider;
			if (!((Object)(object)val3 == (Object)null))
			{
				Bounds bounds = val3.bounds;
				PlotCircle(array, size, bounds.center, bounds.extents.x, Color.blue);
			}
		}
		ExportToPNG(array, size, (TextureFormat)3, "ore-nodes.png");
		return num;
	}

	private static void ExportToPNG(byte[] data, int size, TextureFormat format, string filename)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Expected Obj, but got Unknown
		Texture2D val = new Texture2D(size, size, format, false);
		val.SetPixelData<byte>(data, 0, 0);
		val.Apply();
		byte[] bytes = ImageConversion.EncodeToPNG(val);
		if (!Directory.Exists(Server.rootFolder + "/debug"))
		{
			Directory.CreateDirectory(Server.rootFolder + "/debug");
		}
		File.WriteAllBytes(Server.rootFolder + "/debug/" + filename, bytes);
	}

	private static void PlotCircle(byte[] pixels, int size, Vector3 worldCenter, float worldRadius, Color color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		Vector2i val = (Vector2i)(Vector3Ex.XZ2D(worldCenter) + new Vector2((float)(size / 2), (float)(size / 2)));
		int num = Mathf.RoundToInt(worldRadius);
		int num2 = Mathf.Max(64, num * 4);
		for (int i = 0; i < num2; i++)
		{
			float num3 = (float)i / (float)num2 * MathF.PI * 2f;
			int num4 = val.x + Mathf.RoundToInt(Mathf.Cos(num3) * (float)num);
			int num5 = val.y + Mathf.RoundToInt(Mathf.Sin(num3) * (float)num);
			if (num4 >= 0 && num4 < size && num5 >= 0 && num5 < size)
			{
				long num6 = ((long)num5 * (long)size + num4) * 3;
				pixels[num6] = (byte)(color.r * 255f);
				pixels[num6 + 1] = (byte)(color.g * 255f);
				pixels[num6 + 2] = (byte)(color.b * 255f);
			}
		}
	}
}
