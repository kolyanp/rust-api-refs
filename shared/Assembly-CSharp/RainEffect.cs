using UnityEngine;

public class RainEffect : WeatherEffect
{
	public int FadeStartDistance = 10;

	public int FadeEndDistance = 50;

	public int FadeFalloff = 3;

	public bool Stormy;

	[Tooltip("Peak sideways speed in m/s that gusts push the falling drops at, on top of their own random spread")]
	public float WindSpeed = 1.5f;
}
