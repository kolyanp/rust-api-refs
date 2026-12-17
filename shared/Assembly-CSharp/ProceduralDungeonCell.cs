using UnityEngine;

public class ProceduralDungeonCell : BaseMonoBehaviour, IPrefabPreProcess
{
	public bool north;

	public bool east;

	public bool south;

	public bool west;

	public bool entrance;

	public bool hasSpawn;

	public Transform exitPointHack;

	public SpawnGroup[] spawnGroups;

	public RendererLOD[] mapRendererLods;

	[HideInInspector]
	public uint PrefabID;

	public void Awake()
	{
		spawnGroups = ((Component)this).GetComponentsInChildren<SpawnGroup>();
	}

	public void PreProcess(IPrefabProcessor preProcess, GameObject rootObj, string name, bool serverside, bool clientside, bool bundling)
	{
		PrefabID = StringPool.Get(name);
	}
}
