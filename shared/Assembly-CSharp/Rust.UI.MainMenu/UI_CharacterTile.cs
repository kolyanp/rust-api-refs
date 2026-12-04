using Coffee.UIEffects;
using Facepunch.Flexbox;
using UnityEngine;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_CharacterTile : MonoBehaviour
{
	public RustButton Button;

	public RawImage Icon;

	public Image Swatch;

	public RustText Label;

	[Tooltip("Keep the current icon visible until its replacement is ready, without fading between portraits.")]
	[SerializeField]
	private bool keepIconOnRefresh;

	[SerializeField]
	private CanvasGroup selectionGroup;

	[SerializeField]
	[Range(0f, 1f)]
	private float unselectedAlpha = 0.5f;

	[SerializeField]
	private UIEffect selectionEffect;

	[SerializeField]
	[Range(0f, 1f)]
	private float unselectedDesaturation = 0.85f;

	[SerializeField]
	private FlexTransition hoverTransition;

	[Tooltip("Moves the whole tile: it rises in as the grid rebuilds and lifts while hovered")]
	[SerializeField]
	private FlexGraphicTransform appearTransform;

	[SerializeField]
	private float appearOffset = 8f;

	[SerializeField]
	private SpringSettings appearSpring = new SpringSettings(1f, 14f);

	[Header("Hover")]
	[SerializeField]
	private float hoverLift = 4f;

	[SerializeField]
	private SpringSettings liftSpring = new SpringSettings(1f, 22f);

	[Header("Press Feedback")]
	[SerializeField]
	private FlexGraphicTransform[] pressTargets;

	[Tooltip("Scale a click squashes the press targets down to before they spring back")]
	[SerializeField]
	private float pressScale = 0.92f;

	[SerializeField]
	private SpringSettings pressSpring = new SpringSettings(0.9f, 18f);

	[Tooltip("Lands with a pop when this tile becomes the selected one")]
	[SerializeField]
	private FlexGraphicTransform selectionTransform;

	[SerializeField]
	private float selectionPop = 0.06f;

	[SerializeField]
	private SpringSettings selectionSpring = new SpringSettings(1f, 16f);

	[Tooltip("Fade-in when the grid rebuilds, staggered by tile order. 0 disables it.")]
	[SerializeField]
	private float appearDuration = 0.18f;

	[SerializeField]
	private float appearStagger = 0.02f;

	[SerializeField]
	private GameObject lockIcon;

	[SerializeField]
	private Tooltip tooltip;
}
