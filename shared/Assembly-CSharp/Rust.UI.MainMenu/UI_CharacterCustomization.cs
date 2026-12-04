using Facepunch.Flexbox;
using UnityEngine;

namespace Rust.UI.MainMenu;

public class UI_CharacterCustomization : UI_Page
{
	private enum Category
	{
		BodyType,
		Face,
		Hair,
		FacialHair,
		Extras,
		Underwear
	}

	private const int SkinToneSteps = 5;

	private const float SkinToneMin = 0.15f;

	private const float SkinToneMax = 0.85f;

	private const int FacesPerLineage = 16;

	private const int TileAxis = 0;

	private const int ColourAxis = 1;

	private const int EyeColourAxis = 2;

	private const string IconFolder = "assets/bundled/prefabs/ui/menu2/_pages/character creator/icons";

	private const float IconMorphDuration = 0.06f;

	private const float IconMorphAngle = 30f;

	private const float RiseDistance = 24f;

	public static readonly Phrase LockInPhrase = new Phrase("charactercreator.lockinchanges", "Lock In Changes");

	public static readonly Phrase SavedPhrase = new Phrase("charactercreator.saved", "Saved");

	private static readonly Phrase SkinToneTooltip = new Phrase("charactercreator.tooltip.skintone", "Skin Tone {0}");

	private static readonly Phrase LockedTooltip = new Phrase("charactercreator.tooltip.locked", "You don't own this yet");

	private static readonly Phrase BuyTooltip = new Phrase("charactercreator.tooltip.buy", "You don't own this yet. Click to buy it on Steam");

	private static readonly Phrase ResetTitlePhrase = new Phrase("charactercreator.resettodefaults", "Reset to Defaults");

	private static readonly Phrase ResetBodyPhrase = new Phrase("charactercreator.reset.body", "Do you want to reset?");

	private static readonly Phrase YesPhrase = new Phrase("confirm.yes", "Yes");

	private static readonly Phrase NoPhrase = new Phrase("no", "No");

	[Header("Help")]
	[SerializeField]
	private UI_Window helpWindow;

	[SerializeField]
	private FlexTransition lockInFeedback;

	[SerializeField]
	private RustButton lockInButton;

	[Tooltip("How much bigger Lock In pops when there's first something to lock in")]
	[SerializeField]
	private float lockInPop = 0.08f;

	[SerializeField]
	private SpringSettings lockInPopSpring = new SpringSettings(0.35f, 14f);

	[SerializeField]
	private GameObject cancelButton;

	[Tooltip("Takes the place of Lock In and Cancel while no tab is picked and nothing is waiting to be saved")]
	[SerializeField]
	private RustButton resetButton;

	[Tooltip("Icon-only reset that sits beside Cancel while a tab is open, until there are changes to cancel or lock in")]
	[SerializeField]
	private RustButton resetIconButton;

	[Tooltip("Only on the choose a category screen")]
	[SerializeField]
	private RustButton randomiseButton;

	[Header("Slots")]
	[SerializeField]
	private UI_CharacterTile[] slotTiles;

	[SerializeField]
	private RustText slotNameText;

	[Header("Tabs")]
	[SerializeField]
	private RustButton bodyTypeTab;

	[SerializeField]
	private RustButton faceTab;

	[SerializeField]
	private RustButton hairTab;

	[SerializeField]
	private RustButton facialHairTab;

	[SerializeField]
	private RustButton extrasTab;

	[SerializeField]
	private RustButton underwearTab;

	[Header("Grid")]
	[SerializeField]
	private RustText showingText;

	[SerializeField]
	private Transform tileParent;

	[SerializeField]
	private GameObject tilePrefab;

	[Tooltip("Inactive flex row cloned under tileParent for each row of tiles")]
	[SerializeField]
	private GameObject tileRowTemplate;

	[SerializeField]
	[Min(1f)]
	private int tilesPerRow = 4;

	[Tooltip("The grid and colour strip, faded out until a tab is picked")]
	[SerializeField]
	private CanvasGroup optionsGroup;

	[SerializeField]
	[Range(0f, 1f)]
	private float unpickedOptionsAlpha = 0.3f;

	[SerializeField]
	private CanvasGroup tabsGroup;

	[SerializeField]
	[Range(0f, 1f)]
	private float unpickedTabsAlpha = 0.6f;

	[Tooltip("Shown in the empty bottom bar until a tab is picked")]
	[SerializeField]
	private CanvasGroup selectCategoryHint;

	[SerializeField]
	[Min(0f)]
	private float pickFadeDuration = 0.3f;

	[Tooltip("Faded in each time the page opens")]
	[SerializeField]
	private CanvasGroup[] bottomPanels;

	[Header("Colours")]
	[SerializeField]
	private GameObject colourSelector;

	[SerializeField]
	private RustText colourLabel;

	[SerializeField]
	private Transform colourParent;

	[SerializeField]
	private Transform eyeColourParent;

	[Tooltip("Heads the colour strip on the Face tab only, where it holds skin tones rather than hair colours")]
	[SerializeField]
	private GameObject skinColourIcon;

	[SerializeField]
	private GameObject colourTilePrefab;

	[SerializeField]
	private FlexElement choicesContent;

	[SerializeField]
	[Min(0f)]
	private float noColourPickerSpacing = 32f;

	[Tooltip("Pixels the colour strip slides in from as a tab brings it up")]
	[SerializeField]
	private float colourSlide = 24f;

	[SerializeField]
	private SpringSettings colourSpring = new SpringSettings(0.75f, 12f);

	[Header("Preview")]
	[SerializeField]
	private UI_CharacterPreview preview;

	[SerializeField]
	private FlexTransition orbitTransition;

	[SerializeField]
	private RustButton fullKitToggle;

	[Tooltip("Optional - renders each option tile as your own character wearing it")]
	[SerializeField]
	private UI_CharacterIconRenderer iconRenderer;

	static UI_CharacterCustomization()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected Obj, but got Unknown
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Expected Obj, but got Unknown
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Expected Obj, but got Unknown
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Expected Obj, but got Unknown
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Expected Obj, but got Unknown
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected Obj, but got Unknown
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Expected Obj, but got Unknown
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Expected Obj, but got Unknown
	}
}
