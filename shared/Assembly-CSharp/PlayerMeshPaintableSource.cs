using System;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public abstract class PlayerMeshPaintableSource : BaseMeshPaintableSource
{
	private const string TattooKeyword = "_TATTOOENABLED_ON";

	private const string TattooToggleProperty = "_TattooEnabled";

	private const string TattooUv1Keyword = "_TATTOOUV1_ON";

	private const string TattooUv1ToggleProperty = "_TattooUv1";

	public PlayerModel PlayerModel;

	private static readonly int TattooBaseId = Shader.PropertyToID("_TattooBase");

	private static readonly int TattooFadeId = Shader.PropertyToID("_TattooFade");

	private static readonly int HasTattooId = Shader.PropertyToID("_HasTattoo");

	[NonSerialized]
	public uint loadedCrc;

	[NonSerialized]
	public float fade;

	[NonSerialized]
	private bool hasTattoo;

	public override void UpdateMaterials(MaterialPropertyBlock block, Texture2D textureOverride = null, bool forEditing = false, bool isSelected = false)
	{
		if ((Object)(object)texture != (Object)null)
		{
			block.SetTexture(TattooBaseId, (Texture)(object)texture);
		}
		block.SetFloat(TattooFadeId, fade);
		if ((Object)(object)textureOverride != (Object)null)
		{
			block.SetTexture(replacementTextureName, (Texture)(object)textureOverride);
		}
		hasTattoo = (Object)(object)texture != (Object)null || (Object)(object)block.GetTexture(replacementTextureName) != (Object)null;
		block.SetFloat(HasTattooId, hasTattoo ? 1f : 0f);
	}

	public override void Free()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Expected Obj, but got Unknown
		base.Free();
		loadedCrc = 0u;
		if (hasTattoo)
		{
			MaterialPropertyBlock val = BaseMeshPaintableSource.Block;
			if (val == null)
			{
				MaterialPropertyBlock val2 = new MaterialPropertyBlock();
				BaseMeshPaintableSource.Block = val2;
				val = val2;
			}
			ApplyPropertiesToRenderers(val);
		}
	}

	public void LoadForDisplay(byte[] png)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Expected Obj, but got Unknown
		base.Free();
		texture = new Texture2D(texWidth, texHeight, (TextureFormat)5, true);
		((Object)texture).name = "MeshPaintableSource_" + ((Object)((Component)this).gameObject).name;
		((Texture)texture).wrapMode = (TextureWrapMode)1;
		ImageConversion.LoadImage(texture, png);
		texture.Compress(false);
		texture.Apply(false, true);
		Init();
	}

	public override void ApplyPropertiesToRenderers(MaterialPropertyBlock block)
	{
		PooledList<Renderer> val = Pool.Get<PooledList<Renderer>>();
		GetRenderers((List<Renderer>)(object)val);
		AddLegRenderers((List<Renderer>)(object)val);
		foreach (Renderer item in (List<Renderer>)(object)val)
		{
			if ((Object)(object)item != (Object)null)
			{
				item.GetPropertyBlock(block);
				UpdateMaterials(block, null, forEditing: false, isSelected: true);
				item.SetPropertyBlock(block);
			}
		}
		Pool.Free<PooledList<Renderer>>(ref val);
	}

	private void AddLegRenderers(List<Renderer> renderers)
	{
	}

	protected void AddRenderersFromBodyPart(string partName, List<Renderer> renderers)
	{
	}

	protected void AddRenderersFromClothing(PlayerModelSkin.SkinMaterialType materialType, List<Renderer> renderers)
	{
	}

	private void AddSkinRenderer(PlayerModelSkin skinPart, List<Renderer> renderers)
	{
		Renderer val = default;
		if (((Component)skinPart).TryGetComponent<Renderer>(ref val))
		{
			EnableTattooKeyword(val);
			renderers.Add(val);
		}
	}

	private void EnableTattooKeyword(Renderer renderer)
	{
		bool flag = uvChannel == 1;
		Material[] sharedMaterials = renderer.sharedMaterials;
		foreach (Material val in sharedMaterials)
		{
			if (!((Object)(object)val == (Object)null) && val.HasProperty("_TattooEnabled"))
			{
				val.DisableKeyword("_TATTOOENABLED_ON");
				val.EnableKeyword("_TATTOOENABLED_ON");
				val.SetFloat("_TattooEnabled", 1f);
				val.DisableKeyword("_TATTOOUV1_ON");
				if (flag)
				{
					val.EnableKeyword("_TATTOOUV1_ON");
				}
				if (val.HasProperty("_TattooUv1"))
				{
					val.SetFloat("_TattooUv1", flag ? 1f : 0f);
				}
			}
		}
	}
}
