using UnityEngine;

namespace Rust.UI.MainMenu;

public class UI_PremiumManageModal : UI_Window
{
	[Space]
	[SerializeField]
	private RustIcon statusIcon;

	[SerializeField]
	private RustText statusText;

	[SerializeField]
	private GameObject untilField;

	[SerializeField]
	private RustText untilText;

	[SerializeField]
	private GameObject typeField;

	[SerializeField]
	private RustText typeText;

	[SerializeField]
	private RustText billingText;

	[SerializeField]
	private RustButton cancelButton;
}
