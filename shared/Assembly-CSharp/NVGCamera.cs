using UnityEngine;
using UnityEngine.Rendering;

public class NVGCamera : FacepunchBehaviour, IClothingChanged
{
	public static NVGCamera instance;

	public Volume postProcessVolumeRRP;

	public GameObject lights;
}
