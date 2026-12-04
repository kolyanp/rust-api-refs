using System;
using System.Collections.Generic;
using ConVar;
using Facepunch;
using ProtoBuf;
using UnityEngine;

namespace Rust.Ai.Gen2.Nav;

public class IndependantNavmesh : MonoBehaviour, IServerComponent
{
	public Vector3 size = Vector3.one * 50f;

	public bool canMove;

	public bool buildOnEnable;

	[Tooltip("Bake this navmesh with the hi res build params. Needed for detailed structures like ghost ships, the tile builder only picks hi res by itself for building blocks and monument prevent building volumes")]
	public bool forceHiRes;

	private static SparseGridWithBounds<IndependantNavmesh> navmeshLookup = new SparseGridWithBounds<IndependantNavmesh>();

	private Matrix4x4 buildTimeTransform;

	private Bounds lastBounds;

	public RustNavmesh Navmesh { get; private set; }

	public static bool AnyRegistered => navmeshLookup.Count > 0;

	public Matrix4x4 WorldToNavMatrix
	{
		get
		{
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			if (!canMove)
			{
				return Matrix4x4.identity;
			}
			return buildTimeTransform * ((Component)this).transform.worldToLocalMatrix;
		}
	}

	public Matrix4x4 NavToWorldMatrix
	{
		get
		{
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_0017: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			if (!canMove)
			{
				return Matrix4x4.identity;
			}
			Matrix4x4 worldToNavMatrix = WorldToNavMatrix;
			return worldToNavMatrix.inverse;
		}
	}

	public bool IsBuilt()
	{
		if (Navmesh != null)
		{
			return Navmesh.IsBuilt();
		}
		return false;
	}

	private void OnEnable()
	{
		if (buildOnEnable && (Object)(object)RustNavigation.Instance != (Object)null)
		{
			RustNavigation.Instance.AddNavmesh(this);
		}
	}

	private void OnDisable()
	{
		navmeshLookup.Remove(this);
		if ((Object)(object)RustNavigation.Instance != (Object)null)
		{
			RustNavigation.Instance.RemoveNavmesh(this);
		}
		if (Navmesh != null)
		{
			Navmesh.Dispose();
			Navmesh = null;
		}
	}

	private void LateUpdate()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		if (canMove && Navmesh != null)
		{
			Bounds bounds = GetBounds();
			if (bounds != lastBounds)
			{
				navmeshLookup.Remove(this);
				lastBounds = bounds;
				navmeshLookup.Add(lastBounds, this);
			}
		}
	}

	public void Rebuild(BackgroundTileBuilder tileBuilder, bool synchronous = false)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		buildTimeTransform = ((Component)this).transform.localToWorldMatrix;
		RustNavmesh rustNavmesh = new RustNavmesh(tileBuilder, null, null, GetBounds(), shouldBuild: true, synchronous, forceHiRes, cullTilesFarFromShore: false, canMove ? this : null);
		if (rustNavmesh == null || !rustNavmesh.IsValid())
		{
			RustNavigation.LogError("Failed to build independent navmesh for object " + ((Object)this).name);
			return;
		}
		rustNavmesh.debugName = ((Object)((Component)this).transform.root).name;
		if (Navmesh != null)
		{
			Navmesh.Dispose();
		}
		Navmesh = rustNavmesh;
		navmeshLookup.Remove(this);
		lastBounds = GetBounds();
		navmeshLookup.Add(lastBounds, this);
		if (synchronous)
		{
			RustNavDoorGates.FlushTileReasserts();
		}
	}

	public void RebuildTilesInBounds(Bounds bounds, bool synchronous = false)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		if (Navmesh == null || !Navmesh.IsValid())
		{
			return;
		}
		if (canMove)
		{
			if (AI.logIssues)
			{
				RustNavigation.LogError("Rebuilding single tiles of moving navmesh is not supported.");
			}
			return;
		}
		Navmesh.RebuildTilesInBounds(bounds, canMove || synchronous);
		if (synchronous)
		{
			RustNavDoorGates.FlushTileReasserts();
		}
	}

	public NavVector3 TransformPointFromWorldSpaceToNavSpace(Vector3 worldPoint)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		if (!canMove)
		{
			return new NavVector3(worldPoint);
		}
		Matrix4x4 worldToLocalMatrix = ((Component)this).transform.worldToLocalMatrix;
		Vector3 val = worldToLocalMatrix.MultiplyPoint3x4(worldPoint);
		return new NavVector3(buildTimeTransform.MultiplyPoint3x4(val));
	}

	public Vector3 TransformPointFromNavSpaceToWorldSpace(NavVector3 navSpacePoint)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if (!canMove)
		{
			return navSpacePoint.Value;
		}
		Matrix4x4 val = buildTimeTransform.inverse;
		Vector3 val2 = val.MultiplyPoint3x4(navSpacePoint.Value);
		val = ((Component)this).transform.localToWorldMatrix;
		return val.MultiplyPoint3x4(val2);
	}

	public Vector3 TransformDirectionFromNavSpaceToWorldSpace(NavVector3 navSpaceDirection)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if (!canMove)
		{
			return navSpaceDirection.Value;
		}
		Matrix4x4 val = buildTimeTransform.inverse;
		Vector3 val2 = val.MultiplyVector(navSpaceDirection.Value);
		val = ((Component)this).transform.localToWorldMatrix;
		return val.MultiplyVector(val2);
	}

	public NavVector3 TransformDirectionFromWorldSpaceToNavSpace(Vector3 worldSpaceDirection)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		if (!canMove)
		{
			return new NavVector3(worldSpaceDirection);
		}
		Matrix4x4 worldToLocalMatrix = ((Component)this).transform.worldToLocalMatrix;
		Vector3 val = worldToLocalMatrix.MultiplyVector(worldSpaceDirection);
		return new NavVector3(buildTimeTransform.MultiplyVector(val));
	}

	public bool FillDebugDrawProto(NavMeshData navMeshData, Bounds bounds)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		if (Navmesh == null || !Navmesh.IsValid())
		{
			return false;
		}
		OBB val = new OBB(bounds);
		if (!canMove)
		{
			Navmesh.FillDebugDrawProto(navMeshData, val.ToBounds());
			return true;
		}
		Matrix4x4 worldToNavMatrix = WorldToNavMatrix;
		val.Transform(worldToNavMatrix.GetPosition(), worldToNavMatrix.lossyScale, worldToNavMatrix.rotation);
		Navmesh.FillDebugDrawProto(navMeshData, val.ToBounds(), worldToNavMatrix.inverse);
		return true;
	}

	public static IndependantNavmesh FindNavmeshAtPosition(Vector3 worldPosition)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		PooledHashSet<IndependantNavmesh> val = Pool.Get<PooledHashSet<IndependantNavmesh>>();
		try
		{
			navmeshLookup.FindAll(new Bounds(worldPosition, Vector3.one), (HashSet<IndependantNavmesh>)(object)val);
			foreach (IndependantNavmesh item in (HashSet<IndependantNavmesh>)(object)val)
			{
				if (item.Navmesh != null && item.Navmesh.IsValid())
				{
					Bounds bounds = item.GetBounds();
					if (bounds.Contains(worldPosition))
					{
						return item;
					}
				}
			}
			return null;
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public static void FindNavmeshesInBounds(Bounds bounds, List<IndependantNavmesh> results)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		PooledHashSet<IndependantNavmesh> val = Pool.Get<PooledHashSet<IndependantNavmesh>>();
		try
		{
			navmeshLookup.FindAll(bounds, (HashSet<IndependantNavmesh>)(object)val);
			foreach (IndependantNavmesh item in (HashSet<IndependantNavmesh>)(object)val)
			{
				results.Add(item);
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	private Bounds GetBounds()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		OBB val = new OBB(((Component)this).transform.position, size, ((Component)this).transform.rotation);
		return val.ToBounds();
	}

	public IndependantNavmesh()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
	}
}
