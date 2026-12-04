using Rust.UI;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class TattooStencils : FacepunchBehaviour
{
	private const string GreyscaleSuffix = "_greyscale";

	public MeshPaintController Controller;

	public TattooPainter Painter;

	public Toggle StencilToggle;

	public RustButton GreyscaleToggle;

	public Transform ButtonParentContainer;

	public RustButton ButtonTemplate;

	[FormerlySerializedAs("Stencils")]
	public Texture2D[] BaseStencils;

	public TattooStencilItem[] SteamItemStencils;

	[Tooltip("Brush colour and shape settings, which do nothing to a stencil")]
	public GameObject[] HideWhileStencilling;

	public GameObject RotationControls;

	public Color SelectedOutline = Color.white;

	public TattooStencils()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
	}
}
