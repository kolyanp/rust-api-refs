using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerBodyMeshPaintableSource : PlayerMeshPaintableSource
{
	[NonSerialized]
	public string TorsoPart;

	[NonSerialized]
	public string LegsPart;

	[NonSerialized]
	public string HandsPart;

	[NonSerialized]
	public string FeetPart;

	public override void GetRenderers(List<Renderer> renderers)
	{
		AddRenderersFromBodyPart(TorsoPart, renderers);
		AddRenderersFromBodyPart(LegsPart, renderers);
		AddRenderersFromBodyPart(HandsPart, renderers);
		AddRenderersFromBodyPart(FeetPart, renderers);
		AddRenderersFromClothing(PlayerModelSkin.SkinMaterialType.BODY, renderers);
	}
}
