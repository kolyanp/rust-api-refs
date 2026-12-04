using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Tattoo Palette")]
public class TattooPalette : ScriptableObject
{
	[Min(1f)]
	public int columns = 4;

	[Min(0.1f)]
	[Tooltip("Width:height of each swatch")]
	public float swatchAspect = 1f;

	public Color[] colors;

	public int Rows => Mathf.CeilToInt((float)colors.Length / (float)columns);
}
