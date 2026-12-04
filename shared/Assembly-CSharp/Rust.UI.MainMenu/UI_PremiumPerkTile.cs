using UnityEngine;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_PremiumPerkTile : MonoBehaviour
{
	[SerializeField]
	private Image icon;

	[SerializeField]
	private RustText titleText;

	[SerializeField]
	private RustText subtitleText;

	[SerializeField]
	public CanvasGroup animatedParent;

	[SerializeField]
	private RustButton button;
}
