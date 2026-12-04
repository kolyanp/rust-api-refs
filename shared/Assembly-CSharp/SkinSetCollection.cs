using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Skin Set Collection")]
public class SkinSetCollection : ScriptableObject
{
	[SerializeField]
	private SkinSetSubSet[] Skins;

	[NonSerialized]
	private List<SkinSetSubSet> uniqueBaseSkins;

	private List<SkinSetSubSet> UniqueBaseSkins
	{
		get
		{
			if (uniqueBaseSkins == null)
			{
				uniqueBaseSkins = new List<SkinSetSubSet>();
				if (Skins != null)
				{
					SkinSetSubSet[] skins = Skins;
					foreach (SkinSetSubSet skinSetSubSet in skins)
					{
						if ((Object)(object)skinSetSubSet != (Object)null && !uniqueBaseSkins.Contains(skinSetSubSet))
						{
							uniqueBaseSkins.Add(skinSetSubSet);
						}
					}
				}
			}
			return uniqueBaseSkins;
		}
	}

	public int GetIndex(float meshNumber)
	{
		return Mathf.Clamp(Mathf.FloorToInt(meshNumber * (float)Skins.Length), 0, Skins.Length - 1);
	}

	public SkinSet Get(float meshNumber, float subNumber)
	{
		return Skins[GetIndex(meshNumber)].GetSkinSet(subNumber);
	}

	public int GetUniqueFaceCount()
	{
		return UniqueBaseSkins.Count;
	}

	public float GetCanonicalMeshNumber(int uniqueIndex)
	{
		uniqueIndex = Mathf.Clamp(uniqueIndex, 0, Mathf.Max(0, GetUniqueFaceCount() - 1));
		return ((float)Array.IndexOf(Skins, UniqueBaseSkins[uniqueIndex]) + 0.5f) / (float)Skins.Length;
	}

	public int GetUniqueFaceIndex(float meshNumber)
	{
		return UniqueBaseSkins.IndexOf(Skins[GetIndex(meshNumber)]);
	}

	public int GetSubSkinCount(int uniqueIndex)
	{
		uniqueIndex = Mathf.Clamp(uniqueIndex, 0, Mathf.Max(0, GetUniqueFaceCount() - 1));
		return UniqueBaseSkins[uniqueIndex].SubSkins?.Length ?? 0;
	}
}
