using System;
using System.Collections.Generic;
using Facepunch;
using Rust;
using UnityEngine;

public abstract class BaseMeshPaintableSource : MonoBehaviour, IClientComponent
{
	public Vector4 uvRange = new Vector4(0f, 0f, 1f, 1f);

	public int texWidth = 256;

	public int texHeight = 128;

	public string replacementTextureName = "_DecalTexture";

	public int uvChannel = 1;

	[NonSerialized]
	public Texture2D texture;

	[NonSerialized]
	public bool isSelected;

	[NonSerialized]
	public byte[] uncensoredData;

	protected static MaterialPropertyBlock Block;

	public virtual bool Init()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Expected Obj, but got Unknown
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Expected Obj, but got Unknown
		bool result = false;
		if ((Object)(object)texture == (Object)null)
		{
			texture = new Texture2D(texWidth, texHeight, (TextureFormat)5, false);
			((Object)texture).name = "MeshPaintableSource_" + ((Object)((Component)this).gameObject).name;
			((Texture)texture).wrapMode = (TextureWrapMode)1;
			texture.Clear(Color32.op_Implicit(Color.clear));
			result = true;
		}
		if (Block == null)
		{
			Block = new MaterialPropertyBlock();
		}
		else
		{
			Block.Clear();
		}
		ApplyPropertiesToRenderers(Block);
		return result;
	}

	public virtual void Free()
	{
		if (Object.op_Implicit((Object)(object)texture))
		{
			Object.Destroy((Object)(object)texture);
			texture = null;
		}
	}

	protected virtual void OnDestroy()
	{
		if (Object.op_Implicit((Object)(object)texture))
		{
			Object.Destroy((Object)(object)texture);
		}
	}

	public virtual Transform GetRendererTransform()
	{
		return ((Component)this).transform;
	}

	public virtual void GetRenderers(List<Renderer> renderers)
	{
		((Component)GetRendererTransform()).GetComponentsInChildren<Renderer>(true, renderers);
	}

	public virtual void ApplyPropertiesToRenderers(MaterialPropertyBlock block)
	{
		UpdateMaterials(block, null, forEditing: false, isSelected);
		PooledList<Renderer> val = Pool.Get<PooledList<Renderer>>();
		try
		{
			GetRenderers((List<Renderer>)(object)val);
			foreach (Renderer item in (List<Renderer>)(object)val)
			{
				item.SetPropertyBlock(block);
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public virtual void UpdateMaterials(MaterialPropertyBlock block, Texture2D textureOverride = null, bool forEditing = false, bool isSelected = false)
	{
		block.SetTexture(replacementTextureName, (Texture)(object)(textureOverride ?? texture));
	}

	public virtual Color32[] UpdateFrom(Texture2D input)
	{
		Init();
		uncensoredData = null;
		Color32[] pixels = input.GetPixels32();
		texture.SetPixels32(pixels);
		texture.Apply(true, false);
		return pixels;
	}

	public void Load(byte[] data, bool blur = false)
	{
		uncensoredData = (blur ? data : null);
		if (data != null && data.Length != 0)
		{
			Init();
			if (!SafeImage.TryLoad(texture, data, false, 8192))
			{
				uncensoredData = null;
				Clear();
				return;
			}
			texture.Apply(true, false);
			if (blur)
			{
				UGCCensor.Blur(texture);
			}
		}
		else
		{
			Clear();
		}
	}

	public void Clear()
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)texture == (Object)null))
		{
			texture.Clear(Color32.op_Implicit(new Color(0f, 0f, 0f, 0f)));
			texture.Apply(true, false);
		}
	}

	protected BaseMeshPaintableSource()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
	}
}
