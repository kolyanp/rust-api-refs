using UnityEngine;

[ExecuteAlways]
public class PanelsWorldText : MonoBehaviour, IClientComponent
{
	public enum PrintedScreen
	{
		Text,
		SkullTrophyName,
		HuntingTrophyName,
		OrnateFrameText,
		WantedPosterName,
		BalloonText
	}

	public PrintedScreen screen;

	public bool decal;

	public bool isLocalized;

	[ShowIf("isLocalized", true)]
	public Phrase phrase;

	[ShowIf("isLocalized", false)]
	[TextArea]
	public string text = "";

	[ShowIf("decal", false)]
	public Color colour = Color.white;

	public string style = "";

	public float pixelsPerMetre = 400f;

	public float textureScale = 5f;

	public float drawDistance = 20f;

	public float releaseDistance = 40f;

	public PanelsWorldText()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
	}
}
