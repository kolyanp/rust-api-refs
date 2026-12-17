using UnityEngine;

namespace Facepunch.UI;

public class ESPCanvasUGui : SingletonComponent<ESPCanvasUGui>
{
	public Canvas canvas;

	[Tooltip("Amount of times per second we should update the visible panels")]
	public float RefreshRate = 5f;

	[Tooltip("This object will be duplicated in place")]
	public ESPPlayerInfo Source;

	[Header("Nameplate Properties")]
	public Gradient gradientNormal;

	public Gradient gradientTeam;

	public AccessibilityColourCollection TeamLookup;

	public AccessibilityColourCollection ClanLookup;

	public AccessibilityColourCollection AllyLookup;

	public AccessibilityColourCollection EnemyLookup;
}
