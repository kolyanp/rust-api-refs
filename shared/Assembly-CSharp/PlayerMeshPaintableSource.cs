using System;
using System.Collections.Generic;
using Facepunch;
using UnityEngine;

public abstract class PlayerMeshPaintableSource : BaseMeshPaintableSource
{
	public readonly struct DisplayFile(NetworkableId owner, ulong part, uint crc) : IEquatable<DisplayFile>
	{
		public readonly NetworkableId Owner = owner;

		public readonly ulong Part = part;

		public readonly uint Crc = crc;

		public bool IsValid => Crc != 0;

		public string FileName => $"{Owner.Value}_{Part}_{Crc}.png";

		public bool Equals(DisplayFile other)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			if (Owner == other.Owner && Part == other.Part)
			{
				return Crc == other.Crc;
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (obj is DisplayFile other)
			{
				return Equals(other);
			}
			return false;
		}

		public override int GetHashCode()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return HashCode.Combine<NetworkableId, ulong, uint>(Owner, Part, Crc);
		}

		public override string ToString()
		{
			return FileName;
		}

		public static bool operator ==(DisplayFile a, DisplayFile b)
		{
			return a.Equals(b);
		}

		public static bool operator !=(DisplayFile a, DisplayFile b)
		{
			return !a.Equals(b);
		}
	}

	private const string TattooKeyword = "_TATTOOENABLED_ON";

	private const string TattooToggleProperty = "_TattooEnabled";

	private const string TattooUv1Keyword = "_TATTOOUV1_ON";

	private const string TattooUv1ToggleProperty = "_TattooUv1";

	public PlayerModel PlayerModel;

	private static readonly int TattooBaseId = Shader.PropertyToID("_TattooBase");

	private static readonly int TattooFadeId = Shader.PropertyToID("_TattooFade");

	private static readonly int HasTattooId = Shader.PropertyToID("_HasTattoo");

	[NonSerialized]
	public DisplayFile loadedFile;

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
		Unload();
	}

	private void Unload()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Expected Obj, but got Unknown
		base.Free();
		loadedFile = default;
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
