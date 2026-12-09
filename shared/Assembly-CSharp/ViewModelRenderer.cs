using System.Collections.Generic;
using UnityEngine;

public class ViewModelRenderer : MonoBehaviour, IPrefabPreProcess
{
	public List<Texture2D> cachedTextureRefs = new List<Texture2D>();

	public List<ViewModelDrawEvent> opaqueEvents = new List<ViewModelDrawEvent>();

	public List<ViewModelDrawEvent> transparentEvents = new List<ViewModelDrawEvent>();

	[Tooltip("Set by Cache when an EffectParent moves this into world space: the main camera draws it, so the viewmodel pass only adds its motion vectors")]
	public bool worldSpaceEffect;

	public Matrix4x4 prevModelMatrix;

	private Renderer viewModelRenderer;

	void IPrefabPreProcess.PreProcess(IPrefabProcessor preProcess, GameObject rootObj, string name, bool serverside, bool clientside, bool bundling)
	{
	}
}
