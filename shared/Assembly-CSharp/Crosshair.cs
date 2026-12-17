using UnityEngine;
using UnityEngine.UI;

public class Crosshair : BaseMonoBehaviour
{
	public enum HitKind
	{
		Hit,
		Kill
	}

	public static bool Enabled = true;

	public Image Image;

	public bool IsSettingsPreview;

	public GameObject hitPreviewButton;

	public Canvas reticleCanvas;

	public CanvasGroup reticleAlpha;

	public CrosshairGraphic reticleGraphic;

	public RectTransform hitNotifyMarker;

	public CanvasGroup hitNotifyAlpha;

	public CrosshairGraphic hitNotifyGraphic;

	public static Crosshair instance;

	public static float lastHitTime = 0f;

	public float crosshairAlpha = 1f;

	public float aimconeMultiplier = 3f;

	public float aimconeLerpSpeed = 15f;

	public GameObjectRef pointsSplashEffect;
}
