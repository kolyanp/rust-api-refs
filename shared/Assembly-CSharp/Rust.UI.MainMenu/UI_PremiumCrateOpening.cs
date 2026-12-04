using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Rust.UI.MainMenu;

public class UI_PremiumCrateOpening : UI_Window
{
	[Header("Intro")]
	[SerializeField]
	private VideoPlayer introVideo;

	[SerializeField]
	private RawImage introImage;

	[SerializeField]
	private CanvasGroup intro;

	[Header("Crate")]
	[SerializeField]
	private UI_PremiumCrateViewer crateViewer;

	[SerializeField]
	private CanvasGroup hint;

	[SerializeField]
	private RustText hintText;

	[Tooltip("Light out of the crate's opening before the whiteout covers the screen")]
	[SerializeField]
	private CanvasGroup flash;

	[Tooltip("Soft glows overlapping into one lumpy shape, anchored as shares of the flash so they stretch with it")]
	[SerializeField]
	private Image[] flashBlobs;

	[SerializeField]
	private CanvasGroup whiteout;

	[Tooltip("Fades in to the alpha set here")]
	[SerializeField]
	private CanvasGroup backdrop;
}
