using UnityEngine;

namespace Rust.UI.MainMenu;

public class UI_StorePremiumTile : BaseMonoBehaviour
{
	[SerializeField]
	private HttpImage image;

	[SerializeField]
	private CoverVideo hoverVideo;

	[SerializeField]
	private StoreSource source;

	[SerializeField]
	private RustText timeRemainingText;
}
