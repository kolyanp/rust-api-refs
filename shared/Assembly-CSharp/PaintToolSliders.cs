using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Toggle))]
public class PaintToolSliders : MonoBehaviour
{
	[Tooltip("Prefix of the PlayerPrefs keys this tool's values are saved under")]
	public string SaveKey;

	public float MinSize = 1f;

	public float MaxSize = 20f;

	public float DefaultSize = 5f;

	public float DefaultSpacing = 0.25f;

	public float DefaultOpacity = 1f;
}
