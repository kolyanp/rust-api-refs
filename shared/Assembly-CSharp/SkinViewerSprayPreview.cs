using UnityEngine;

public class SkinViewerSprayPreview : MonoBehaviour, IClientComponent
{
	[Tooltip("Its last material draws the spray from UV2")]
	[SerializeField]
	private Renderer wall;

	[Tooltip("Hidden while a spray shows")]
	[SerializeField]
	private Renderer wallpaper;

	[SerializeField]
	private Light sprayHighlight;

	[SerializeField]
	private Vector2 wallMiddleUv2 = new Vector2(0.5f, 0.5f);

	[SerializeField]
	private float uv2PerMetre = 0.308f;

	[Tooltip("Seconds on each spray of a pack")]
	[SerializeField]
	private float interval = 4f;

	public SkinViewerSprayPreview()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
	}
}
