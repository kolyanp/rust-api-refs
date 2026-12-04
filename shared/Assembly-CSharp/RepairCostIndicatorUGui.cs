using UnityEngine;

public class RepairCostIndicatorUGui : SingletonComponent<RepairCostIndicatorUGui>, IClientComponent
{
	public RepairCostIndicatorRow[] Rows;

	public CanvasGroup Fader;
}
