using UnityEngine;

public class RoofRainAmbience : SingletonComponent<RoofRainAmbience>, IClientComponent
{
	public MaterialSound RoofSounds;

	[Tooltip("Scales every roof rain loop without touching their shared sound definitions. Boosting stops where a loop reaches full AudioSource volume")]
	[Range(0f, 2f)]
	public float Volume = 1f;

	[Range(1f, 4f)]
	public int EmitterCount = 3;

	public float EmitterRadius = 6f;

	public Vector2 EmitterLifetime = new Vector2(3f, 6f);

	public float FadeTime = 3f;

	[Tooltip("Fade in when stepping under cover, emitters drifting to a new cell keep using FadeTime")]
	public float CoverFadeInTime = 1.5f;

	[Tooltip("Low-pass cutoff in Hz for outdoor ambience while under cover")]
	public float OutdoorCutoff = 1500f;

	public RoofRainAmbience()
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
	}
}
