using UnityEngine;
using UnityEngine.Rendering;

public class OxygenOverlay : MonoBehaviour
{
	[SerializeField]
	private Volume postProcessVolumeRRP;

	[SerializeField]
	private float smoothTime = 1f;

	[Tooltip("If true, only show this effect when the player is mounted in a submarine.")]
	[SerializeField]
	private bool submarinesOnly;
}
