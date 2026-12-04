using UnityEngine;

public class RainBenchmarkScene : BenchmarkScene
{
	[Tooltip("Waypoints the camera flies through, in order, over the whole benchmark")]
	public Transform[] CameraPath;

	[Tooltip("Weather applied for the run, a stormy preset so the stormy rain effect plays")]
	public WeatherPreset Weather;

	[Tooltip("Overrides graphics.advancedweather for the run in the editor only, builds use the machine's saved setting")]
	public bool EditorToggleAdvancedEffects;
}
