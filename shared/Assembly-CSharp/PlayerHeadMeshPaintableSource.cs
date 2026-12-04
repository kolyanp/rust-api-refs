using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHeadMeshPaintableSource : PlayerMeshPaintableSource
{
	[NonSerialized]
	public string HeadPart;

	public override void GetRenderers(List<Renderer> renderers)
	{
		AddRenderersFromBodyPart(HeadPart, renderers);
		AddRenderersFromClothing(PlayerModelSkin.SkinMaterialType.HEAD, renderers);
	}
}
