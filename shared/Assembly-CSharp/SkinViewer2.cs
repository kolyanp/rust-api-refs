using System.Collections.Generic;
using Rust.Workshop;
using UnityEngine;
using UnityEngine.Rendering;

public class SkinViewer2 : SingletonComponent<SkinViewer2>
{
	public Camera cam;

	public Camera viewmodelCam;

	private ViewModelCamera viewmodelCamComponent;

	[SerializeField]
	private GameObject parent;

	[SerializeField]
	private GameObject modelsParent;

	[SerializeField]
	private GameObject defaultLightingRig;

	[SerializeField]
	private GameObject vmLightingRig;

	[SerializeField]
	private Cubemap reflectionCubemap;

	private Cubemap originalReflectionCubemap;

	private DefaultReflectionMode originalReflectionMode;

	private bool hasStoredReflectionSettings;

	public List<SkinViewerRenderSettings> renderSettings;

	[Space]
	[SerializeField]
	private SkinViewerRenderSettings charmTemplateSettings;

	[Tooltip("For tattoo stencils and packs")]
	[SerializeField]
	private SkinViewerRenderSettings tattooTemplateSettings;

	[SerializeField]
	private SkinViewerRenderSettings wallTemplateSettings;

	[SerializeField]
	private SkinViewerRenderSettings floorTemplateSettings;

	[SerializeField]
	private SkinViewerRenderSettings ceilingTemplateSettings;

	[SerializeField]
	private SkinViewerRenderSettings emojiTemplateSettings;

	[SerializeField]
	private Vector3 charmSpawnPos;

	[SerializeField]
	private Vector3 charmSpawnRot;

	[Header("View on player")]
	[SerializeField]
	private float playerScale = 0.3f;

	[SerializeField]
	private Vector3 playerPosition = new Vector3(0f, 1.585f, 0f);

	[SerializeField]
	private Vector2 playerZoom = new Vector2(30f, 6f);

	[SerializeField]
	private float playerTilt = 10f;

	[SerializeField]
	private GameObject playerLightingRig;

	[Tooltip("Copy of the player rig with every light at 1.42x, so dark skin reads as well as light skin. Retune both together.")]
	[SerializeField]
	private GameObject playerDarkSkinLightingRig;

	[Tooltip("Skin darker than this, as it renders with its tone, uses the dark skin rig.")]
	[SerializeField]
	private float darkSkinBelow = 0.4f;

	private CoverImage targetImage;

	private static Item[] schemaItems;

	private readonly Dictionary<Transform, Quaternion> authoredModelRotations = new Dictionary<Transform, Quaternion>();

	private BaseViewModel currentBaseViewModel;

	private ItemDefinition currentItemDef;

	private AccessoryItem currentAccessoryItem;

	private GameObject currentCharmWorldModel;

	private readonly List<TattooStencilItem> currentTattooStencils = new List<TattooStencilItem>();

	private readonly List<ItemSkin> currentSprays = new List<ItemSkin>();

	private RustEmojiConfig currentEmoji;

	private bool currentItemIsMelee;

	private bool currentItemHasADS;

	private GameObject currentEntityPrefab;

	private int currentSkinID;

	private ulong currentWorkshopID;

	private int setGeneration;

	private Transform playerRoot;

	private Renderer[] playerWornRenderers;

	private PlayerModel currentPlayerModel;

	private static readonly List<string> requiredAssetScenes = new List<string> { "AssetScene-prefabs" };

	private const float DefaultWindowedZoom = 25f;

	public GameObject currentSkinGameObject { get; private set; }

	public GameObject currentViewmodelGameObject { get; private set; }

	public SkinViewerModelAnimator currentModelAnimator { get; private set; }

	public bool isShowingViewmodel { get; private set; }

	public bool isViewmodelAdsing { get; private set; }

	public bool isShowingPlayer => (Object)(object)currentPlayerModel != (Object)null;

	public Transform PlayerTarget
	{
		get
		{
			if (!isShowingPlayer)
			{
				return null;
			}
			return playerRoot;
		}
	}

	public float WindowedZoom
	{
		get
		{
			SkinViewerImageZoom skinViewerImageZoom = default;
			if (!((Object)(object)targetImage != (Object)null) || !((Component)targetImage).TryGetComponent<SkinViewerImageZoom>(ref skinViewerImageZoom))
			{
				return 25f;
			}
			return skinViewerImageZoom.zoom;
		}
	}

	public bool IsOpen => parent.activeSelf;

	public SkinViewer2()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
	}
}
