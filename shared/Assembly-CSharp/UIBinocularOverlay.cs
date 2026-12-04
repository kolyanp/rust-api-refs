using Rust.UI;
using UnityEngine;

public class UIBinocularOverlay : UIBlackoutOverlayUGui, IShadowGroupVisibility
{
	public RustText RangeText;

	public CanvasGroup RangeGroup;

	public RectTransform RangeTransform;

	public Vector2 RangeScreenPosition = new Vector2(0f, 0f);

	public Material binocularEffectMaterial;

	public bool ShouldUpdateShadows => RangeGroup.alpha > 0f;

	public UIBinocularOverlay()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
	}
}
