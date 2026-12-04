using System;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public class MeshPaintableSource : BaseMeshPaintableSource
{
	public float cameraFOV = 60f;

	public float cameraDistance = 2f;

	public GameObject sourceObject;

	public Mesh collisionMesh;

	public Vector3 localPosition;

	public Vector3 localRotation;

	public bool applyToAllRenderers = true;

	public Renderer[] extraRenderers;

	public bool paint3D;

	public bool applyToSkinRenderers = true;

	public bool applyToFirstPersonLegs = true;

	public List<Renderer> ignoreRenderers;

	[NonSerialized]
	public Renderer legRenderer;

	public override Transform GetRendererTransform()
	{
		if (applyToSkinRenderers)
		{
			BaseEntity componentInParent = ((Component)this).GetComponentInParent<BaseEntity>(true);
			if (componentInParent != null)
			{
				return ((Component)componentInParent).transform;
			}
		}
		if (!applyToAllRenderers)
		{
			return base.GetRendererTransform();
		}
		return ((Component)this).transform.root;
	}

	public override void GetRenderers(List<Renderer> renderers)
	{
		base.GetRenderers(renderers);
		PlayerModelSkin playerModelSkin = default;
		for (int num = renderers.Count - 1; num >= 0; num--)
		{
			Renderer val = renderers[num];
			if (!((Object)(object)val == (Object)null))
			{
				List<Renderer> list = ignoreRenderers;
				if ((list == null || !list.Contains(val)) && (applyToSkinRenderers || !((Component)val).TryGetComponent<PlayerModelSkin>(ref playerModelSkin)))
				{
					continue;
				}
			}
			renderers.RemoveAt(num);
		}
		if (extraRenderers != null)
		{
			Renderer[] array = extraRenderers;
			foreach (Renderer val2 in array)
			{
				if ((Object)(object)val2 != (Object)null)
				{
					renderers.Add(val2);
				}
			}
		}
		if (applyToFirstPersonLegs && (Object)(object)legRenderer != (Object)null)
		{
			renderers.Add(legRenderer);
		}
	}

	public override bool Init()
	{
		if (!base.Init())
		{
			return false;
		}
		RefreshExtraRenderers();
		((Component)this).gameObject.BroadcastRefresh();
		return true;
	}

	private void RefreshExtraRenderers()
	{
		if (extraRenderers != null)
		{
			Renderer[] array = extraRenderers;
			foreach (Renderer val in array)
			{
				if ((Object)(object)val != (Object)null)
				{
					((Component)val).gameObject.BroadcastRefresh();
				}
			}
		}
		if (applyToFirstPersonLegs && (Object)(object)legRenderer != (Object)null)
		{
			((Component)legRenderer).gameObject.BroadcastRefresh();
		}
	}

	public override void Free()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected Obj, but got Unknown
		base.Free();
		if (BaseMeshPaintableSource.Block == null)
		{
			BaseMeshPaintableSource.Block = new MaterialPropertyBlock();
		}
		BaseMeshPaintableSource.Block.Clear();
		PooledList<Renderer> val = Pool.Get<PooledList<Renderer>>();
		try
		{
			GetRenderers((List<Renderer>)(object)val);
			foreach (Renderer item in (List<Renderer>)(object)val)
			{
				item.SetPropertyBlock(BaseMeshPaintableSource.Block);
			}
			RefreshExtraRenderers();
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}
}
