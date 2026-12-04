using System.Collections.Generic;
using ConVar;
using Rust.Ai.Gen2.Nav;
using UnityEngine;

public static class DungeonNavmesh
{
	public static void RegisterTunnelRegions(IEnumerable<GameObject> roots)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)RustNavigation.Instance == (Object)null)
		{
			return;
		}
		foreach (GameObject root in roots)
		{
			if (!((Object)(object)root == (Object)null))
			{
				bool hasFootprint = false;
				Bounds footprint = default;
				NavMeshTools.EncapsulateNavmeshColliders(root, ref footprint, ref hasFootprint);
				if (hasFootprint)
				{
					RustNavigation.Instance.AddTunnelRegion(footprint);
				}
				else if (AI.logIssues)
				{
					NavMeshTools.LogWarning("Tunnel cell " + ((Object)root).name + " has no bakeable colliders, its tiles stay subject to the open sea cull.");
				}
			}
		}
	}
}
