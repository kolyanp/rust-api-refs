using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public class UI_HistoryGraph : MaskableGraphic
{
	[SerializeField]
	private Color trackColor;

	[SerializeField]
	private Color gridColor;

	[SerializeField]
	private Color crosshairColor;

	[SerializeField]
	private Color ringColor;

	[Tooltip("Steps the scale in powers of two instead of 1, 2, 5, so byte sizes land on whole kb and mb")]
	[SerializeField]
	private bool binaryScale;

	[Tooltip("Space kept clear right of the plot for the value labels, and below it for the time labels")]
	[SerializeField]
	private float axisWidth;

	[SerializeField]
	private float timeHeight;

	[SerializeField]
	private float dotRadius = 4f;

	[SerializeField]
	private RustText maxLabel;

	[SerializeField]
	private RustText midLabel;

	[SerializeField]
	private Tooltip tooltip;
}
