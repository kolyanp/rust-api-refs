using Coffee.UIEffects;
using Facepunch.Flexbox;
using UnityEngine;

namespace Rust.UI.MainMenu;

public class UI_PremiumWindow : UI_Window
{
	[Space]
	[SerializeField]
	private UI_StoreItemGrid itemGrid;

	[Space]
	[SerializeField]
	private UI_SkinInfoPanel skinInfoPanel;

	[SerializeField]
	private RustText timeLeftText;

	[SerializeField]
	private FlexTransition crossFadeTransition;

	[Header("Ownership")]
	[SerializeField]
	private GameObject notOwnedGroup;

	[SerializeField]
	private GameObject ownedGroup;

	[SerializeField]
	private RustText ownedTimeLeftText;

	[SerializeField]
	private RustText monthsRemainingText;

	[Header("Pack")]
	[SerializeField]
	private HttpImage packBranding;

	[SerializeField]
	private UIGradient backgroundAccent;

	[Header("Skin Viewer")]
	[SerializeField]
	private CoverImage skinViewerImage;

	[SerializeField]
	private GameObject icon3D;

	[SerializeField]
	private UI_PremiumGodRays godRays;

	[SerializeField]
	private GameObject loadingOverlay;

	[Header("Tiles")]
	[SerializeField]
	private float autoCycleInterval = 8f;

	[SerializeField]
	private RectTransform cycleProgress;

	[Header("Launch Reward")]
	[Tooltip("The launch reward's tile and the divider after it")]
	[SerializeField]
	private GameObject launchRewardGroup;

	[SerializeField]
	private UI_StoreItemGrid launchRewardGrid;

	[Header("Perks")]
	[SerializeField]
	private Transform perkTileParent;

	[SerializeField]
	private UI_PremiumPerkTile perkTilePrefab;

	[SerializeField]
	private UI_PremiumPerkModal perkModalPrefab;

	[Header("Opening")]
	[SerializeField]
	private CanvasGroup openFade;

	[Header("Subscribe")]
	[SerializeField]
	private UI_PremiumSubscribeModal subscribeModalPrefab;

	[SerializeField]
	private UI_PremiumManageModal manageModalPrefab;

	[SerializeField]
	private RustText subscribeButtonText;

	[Header("Locked")]
	[SerializeField]
	private GameObject lockedGroup;

	public static UI_PremiumWindow Instance { get; private set; }
}
