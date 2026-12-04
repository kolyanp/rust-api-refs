using System.Collections.Generic;
using Development.Attributes;
using UnityEngine;

[ResetStaticFields]
public class OutlineManager : MonoBehaviour, IClientComponent
{
	public List<OutlineObject> objectsToRender;

	public float blurAmount = 2f;
}
