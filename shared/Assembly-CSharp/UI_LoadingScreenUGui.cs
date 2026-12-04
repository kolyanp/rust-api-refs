using Rust.UI;
using TMPro;
using UnityEngine;

public class UI_LoadingScreenUGui : SingletonComponent<UI_LoadingScreenUGui>
{
	private bool _isOpen;

	[Header("Loading Screen References - UI")]
	public Canvas canvas;

	public CanvasGroup panel;

	public CanvasGroup blackout;

	public NeedsCursor needsCursor;

	public TextMeshProUGUI title;

	public TextMeshProUGUI subtitle;

	public HttpImage[] backgroundHttpImages = new HttpImage[5];

	public GameObject infoHeader;

	public GameObject demoBlock;

	public GameObject serverBlock;

	public RustButton cancelButton;

	[Header("Loading Screen References - Server Info")]
	public RustText serverName;

	public RustText serverPlayers;

	public RustText serverMode;

	public RustText serverMap;

	public RustText serverWiped;

	public HttpImage serverLogoImage;

	public ServerBrowserTagList serverTags;

	[Header("Loading Screen References - Demo Info")]
	public RustText demoName;

	public RustText demoLength;

	public RustText demoDate;

	public RustText demoMap;

	[Header("Loading Screen References - Tips and Warnings")]
	public MenuTip menuTip;

	public GameObject performanceWarning;

	public GameObject pingWarning;

	public RustText pingWarningText;

	[Header("Loading Screen References - Audio")]
	public AudioSource music;

	[Header("Loading Screen References - Settings")]
	[Tooltip("Ping must be at least this many ms higher than the server browser ping")]
	public int minPingDiffToShowWarning = 50;

	[Tooltip("Ping must be this many times higher than the server browser ping")]
	public float pingDiffFactorToShowWarning = 2f;

	[Tooltip("Number of ping samples required before showing the warning")]
	public int requiredPingSampleCount = 10;

	public static Phrase pingWarningPhrase = new Phrase("loading.ping-warning", "<color=#FFF><size=20>PING WARNING</size></color>\nThis server's ping on the server browser ({0} ms) is much lower than the ping you are getting after connecting to the server ({1} ms). This could mean that this server is located far away and you will have a less than ideal playing experience while on this server.");

	public static Phrase vanillaPhrase = new Phrase("loading.mode.vanilla", "vanilla");

	public static bool isOpen
	{
		get
		{
			UI_LoadingScreenUGui instance = SingletonComponent<UI_LoadingScreenUGui>.Instance;
			if ((Object)(object)instance == (Object)null)
			{
				return false;
			}
			if (!instance._isOpen)
			{
				return false;
			}
			Canvas val = instance.canvas;
			if (!((Behaviour)val).enabled)
			{
				return false;
			}
			GameObject gameObject = ((Component)instance).gameObject;
			CanvasGroup val2 = instance.panel;
			if ((Object)(object)((Component)val).gameObject != (Object)(object)gameObject)
			{
				return false;
			}
			if ((Object)(object)((Component)val2).gameObject != (Object)(object)gameObject)
			{
				return false;
			}
			return val2.alpha > 0f;
		}
	}

	public static string Text { get; private set; }

	public static void Update(string strType)
	{
	}

	public static void Update(string strType, string strSubtitle)
	{
	}

	static UI_LoadingScreenUGui()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected Obj, but got Unknown
	}
}
