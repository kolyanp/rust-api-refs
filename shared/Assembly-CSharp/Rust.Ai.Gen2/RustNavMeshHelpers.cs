using ConVar;
using Rust.Ai.Gen2.Nav;
using UnityEngine;
using UnityEngine.AI;

namespace Rust.Ai.Gen2;

public static class RustNavMeshHelpers
{
	public const int AllAreas = -1;

	public static int GetAreaFromName(string areaName)
	{
		return NavMesh.GetAreaFromName(areaName);
	}

	public static bool SamplePosition(Vector3 sourcePositionWS, out NavMeshHit hitWS, float maxDistance, int areaMask, bool allowNpcDoors = false)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		hitWS = default;
		IndependantNavmesh independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(sourcePositionWS);
		NavHit hit;
		if ((Object)(object)independantNavmesh != (Object)null && independantNavmesh.Navmesh != null && independantNavmesh.Navmesh.IsBuilt())
		{
			NavVector3 position = independantNavmesh.TransformPointFromWorldSpaceToNavSpace(sourcePositionWS);
			if (!independantNavmesh.Navmesh.SamplePosition(position, out hit, Vector3.one * maxDistance, allowNpcDoors))
			{
				return false;
			}
			hitWS = hit.ToUnity();
			hitWS.position = independantNavmesh.TransformPointFromNavSpaceToWorldSpace(hit.position);
			hitWS.normal = independantNavmesh.TransformDirectionFromNavSpaceToWorldSpace(hit.normal);
			return true;
		}
		if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Trying to sample position on the navmesh before it's built. This will always fail. Make sure to check IsDefaultNavmeshBuilt() before sampling positions.");
			}
			hitWS = default;
			return false;
		}
		if (!RustNavigation.Instance.DefaultNavmesh.SamplePosition(new NavVector3(sourcePositionWS), out hit, Vector3.one * maxDistance, allowNpcDoors))
		{
			return false;
		}
		hitWS = hit.ToUnity();
		return true;
	}

	public static bool Raycast(Vector3 sourcePositionWS, Vector3 targetPositionWS, out NavMeshHit hitWS, int areaMask, bool allowNpcDoors = false)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		hitWS = default;
		IndependantNavmesh independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(sourcePositionWS);
		if ((Object)(object)independantNavmesh != (Object)null && independantNavmesh.Navmesh != null && independantNavmesh.Navmesh.IsBuilt())
		{
			NavVector3 startPos = independantNavmesh.TransformPointFromWorldSpaceToNavSpace(sourcePositionWS);
			NavVector3 endPos = independantNavmesh.TransformPointFromWorldSpaceToNavSpace(targetPositionWS);
			bool result = independantNavmesh.Navmesh.Raycast(startPos, endPos, out var hit, allowNpcDoors);
			hitWS = hit.ToUnity();
			hitWS.position = independantNavmesh.TransformPointFromNavSpaceToWorldSpace(hit.position);
			hitWS.normal = independantNavmesh.TransformDirectionFromNavSpaceToWorldSpace(hit.normal);
			return result;
		}
		if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Trying to raycast on the navmesh before it's built. This will always fail. Make sure to check IsDefaultNavmeshBuilt() before raycasting.");
			}
			hitWS = default;
			hitWS.position = Vector3.negativeInfinity;
			return false;
		}
		bool result2 = RustNavigation.Instance.DefaultNavmesh.Raycast(new NavVector3(sourcePositionWS), new NavVector3(targetPositionWS), out var hit2, allowNpcDoors);
		hitWS = hit2.ToUnity();
		return result2;
	}

	public static bool CalculatePath(Vector3 sourcePositionWS, Vector3 targetPositionWS, NavMeshQueryFilter filter, RustNavMeshPath pathNS, bool allowNpcDoors = false)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		return CalculatePath(sourcePositionWS, targetPositionWS, filter.areaMask, pathNS, allowNpcDoors);
	}

	public static bool CalculatePath(Vector3 sourcePositionWS, Vector3 targetPositionWS, int areaMask, RustNavMeshPath pathNS, bool allowNpcDoors = false)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		pathNS.corners.Clear();
		IndependantNavmesh independantNavmesh = IndependantNavmesh.FindNavmeshAtPosition(sourcePositionWS);
		if ((Object)(object)independantNavmesh != (Object)null && independantNavmesh.Navmesh != null && independantNavmesh.Navmesh.IsBuilt())
		{
			NavVector3 start = independantNavmesh.TransformPointFromWorldSpaceToNavSpace(sourcePositionWS);
			NavVector3 end = independantNavmesh.TransformPointFromWorldSpaceToNavSpace(targetPositionWS);
			if (!independantNavmesh.Navmesh.CalculatePath(start, end, pathNS, allowNpcDoors))
			{
				return false;
			}
			return true;
		}
		if (!RustNavigation.Instance.IsDefaultNavmeshBuilt())
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Trying to calculate a path on the navmesh before it's built. This will always fail. Make sure to check IsDefaultNavmeshBuilt() before calculating paths.");
			}
			pathNS.Reset();
			return false;
		}
		return RustNavigation.Instance.DefaultNavmesh.CalculatePath(new NavVector3(sourcePositionWS), new NavVector3(targetPositionWS), pathNS, allowNpcDoors);
	}
}
