using UnityEngine;

public class TattooPaletteView : MonoBehaviour, IClientComponent
{
	public TattooPalette palette;

	public MeshPaintController paintController;

	public float spacing = 2f;

	public Color selectedOutline = Color.white;

	public TattooPaletteView()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
	}
}
