using UnityEngine;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_PremiumPerkModal : UI_Window
{
	[Space]
	[SerializeField]
	private Image logo;

	[SerializeField]
	private RustText titleText;

	[SerializeField]
	private RustText subtitleText;

	[SerializeField]
	private RustText descriptionText;

	[SerializeField]
	private CanvasGroup previousButton;

	[SerializeField]
	private CanvasGroup nextButton;

	[Header("Pages")]
	[Tooltip("Copied for each perk")]
	[SerializeField]
	private Image pageTemplate;

	[SerializeField]
	private Color pageColour;

	[SerializeField]
	private Color currentPageColour;
}
