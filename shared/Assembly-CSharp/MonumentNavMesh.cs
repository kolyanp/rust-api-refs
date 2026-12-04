using System.Collections;
using ConVar;
using Rust.Ai;
using Rust.Ai.Gen2.Nav;
using UnityEngine;

public class MonumentNavMesh : FacepunchBehaviour, IServerComponent
{
	[Tooltip("How many cells to use squared")]
	public int CellCount = 1;

	[Tooltip("The size of each cell for async object gathering")]
	public int CellSize = 80;

	public int Height = 100;

	[Tooltip("Use the bounds specified in editor instead of generating it from cellsize * cellcount")]
	public bool overrideAutoBounds;

	[Tooltip("Bounds which are auto calculated from CellSize * CellCount")]
	public Bounds Bounds;

	public bool offsetBoundsByCenterPoint;

	private bool outsideDefaultNavmesh;

	private IndependantNavmesh independantNavmesh;

	public bool IsBuilding
	{
		get
		{
			if (!outsideDefaultNavmesh)
			{
				return !RustNavigation.Instance.IsDefaultNavmeshBuilt();
			}
			if ((Object)(object)independantNavmesh != (Object)null)
			{
				return !independantNavmesh.IsBuilt();
			}
			return true;
		}
	}

	public Bounds GetBounds()
	{
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		if (!overrideAutoBounds)
		{
			Bounds.size = new Vector3((float)(CellSize * CellCount), (float)Height, (float)(CellSize * CellCount));
		}
		Bounds result = new Bounds(Bounds.center, Bounds.size);
		if (offsetBoundsByCenterPoint)
		{
			result.center = ((Component)this).transform.TransformPoint(Bounds.center);
		}
		else
		{
			result.center = ((Component)this).transform.position;
		}
		return result;
	}

	private void OnEnable()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		Bounds defaultNavmeshBounds = RustNavmesh.DefaultNavmeshBounds;
		outsideDefaultNavmesh = !defaultNavmeshBounds.Contains(((Component)this).transform.position);
	}

	public IEnumerator UpdateNavMeshAndWait()
	{
		if (!AiManager.nav_disable && AI.npc_enable && outsideDefaultNavmesh)
		{
			if (!((Component)this).TryGetComponent<IndependantNavmesh>(ref this.independantNavmesh))
			{
				this.independantNavmesh = ((Component)this).gameObject.AddComponent<IndependantNavmesh>();
			}
			IndependantNavmesh independantNavmesh = this.independantNavmesh;
			Bounds bounds = GetBounds();
			independantNavmesh.size = bounds.size;
			RustNavigation.Instance.AddNavmesh(this.independantNavmesh);
		}
		yield break;
	}
}
