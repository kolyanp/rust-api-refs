using UnityEngine;

public class BuildCostIndicatorUGui : SingletonComponent<BuildCostIndicatorUGui>, IClientComponent
{
	public BuildCostIndicatorRow[] Rows;

	public CanvasGroup Fader;
}
