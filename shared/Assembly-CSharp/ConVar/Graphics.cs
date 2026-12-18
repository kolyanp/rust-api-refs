using Rust.Workshop;
using UnityEngine;

namespace ConVar;

[Factory("graphics")]
public class Graphics : ConsoleSystem
{
	private static readonly int shadowFilterQualityId = Shader.PropertyToID("_ShadowFilterQuality");

	[ClientVar(Help = "(Generated) When enabled, outputs detailed per-pass profiling data for the post-processing stack to the profiler; useful for identifying expensive post-processing passes")]
	public static bool detailed_postprocessing_profiling = false;

	private static int chosenVsyncMode = 0;

	private static int chosenGiQuality = 1;

	[ClientVar(Saved = true, Help = "(Generated) Shadow quality mode: 1 = hard, 2 = soft (PCF), 3 = high quality (PCSS), 4 = very high quality; higher modes are more expensive")]
	public static int shadowmode = 2;

	private static int _shadowlights = 1;

	private static int _shadowFilterQuality = 1;

	[ClientVar(DeveloperOnly = true, Help = "(Generated) Developer-only: when enabled, grass geometry casts shadows; disabled by default due to performance cost on GPU shadow rendering")]
	public static bool grassShadowsEnabled = false;

	[ClientVar(Saved = true, Help = "(Generated) When enabled, renders screen-space contact shadows to add fine-detail shadows at object contact points not covered by shadow maps")]
	public static bool contactshadows = false;

	[ClientVar(Saved = true, Help = "When enabled, rain wets surfaces, falling drops pick up nearby lights and sheltered spots are traced around the camera. Costs CPU and GPU")]
	public static bool advancedweather = true;

	[ClientVar(Help = "While loading, draws every material's shader variants offscreen so drivers compile them before gameplay instead of during it")]
	public static bool shaderwarmup = true;

	[ClientVar(Help = "Scales how strongly rain wetness shows: 0 hides it, higher values exaggerate it")]
	public static float rainwetness_strength = 3f;

	[ClientVar(Help = "Size of rain streaks running down walls: 1 is the authored size, lower is finer")]
	public static float rainwetness_wall_scale = 0.25f;

	[ClientVar(Help = "Size of rain ripples on floors and other flat surfaces: 1 is the authored size, lower is finer")]
	public static float rainwetness_floor_scale = 0.4f;

	[ClientVar(Help = "Size of terrain rain wetness patches in metres", DeveloperOnly = true)]
	public static float rainwetness_terrain_noise_scale = 5f;

	[ClientVar(Help = "Contrast of terrain rain wetness patches from 0 to 1, with 0 disabling the noise", DeveloperOnly = true)]
	public static float rainwetness_terrain_noise_strength = 0.4f;

	[ClientVar(Help = "Size of rain drops on held items and hands: 1 is the authored size, lower is finer")]
	public static float rainwetness_viewmodel_scale = 0.8f;

	[ClientVar(Help = "Size of rain drops on player models: 1 is the authored size, lower is finer")]
	public static float rainwetness_playermodel_scale = 1f;

	[ClientVar(Help = "How strongly rain drops on player models focus and shadow the light reaching the skin under them: 0 turns it off")]
	public static float rainwetness_caustics = 1.3f;

	[ClientVar(Help = "Brightness of light scattered by falling rain drops: 0 leaves only ambient light on them")]
	public static float rainlight_strength = 2f;

	[ClientVar(Help = "How strongly rain drops scatter light towards the camera: 0 scatters evenly, close to 1 only glows when backlit")]
	public static float rainlight_scatter = 0.6f;

	[ClientVar(Help = "Extra brightness from point and spot lights on rain drops, on top of rainlight_strength, so lamps stand out over moonlight")]
	public static float rainlight_local = 4f;

	[ClientVar(Help = "Brightness of distance flares glinting through falling rain: 0 turns it off")]
	public static float rainlight_flare = 0.0003f;

	[ClientVar(Help = "How tight the glint around distance flares in the rain is: towards 1 only drops right in front of a flare light up")]
	public static float rainlight_flare_scatter = 0.7f;

	[ClientVar(Help = "Rays per frame spent mapping which surfaces around the camera are sheltered from rain")]
	public static int rainshadow_rays = 1024;

	[ClientVar(Help = "Draws the rain shadow heights around the camera, red where they cover the camera")]
	public static bool rainshadow_debug = false;

	[ClientVar(Saved = true, Help = "(Generated) Maximum camera draw distance in metres; objects beyond this distance are culled; lower values improve GPU performance at the cost of view distance")]
	public static float drawdistance = 2500f;

	private static float _fov = 75f;

	[ClientVar(Help = "(Generated) When enabled, the in-game HUD is visible; disable to hide all HUD elements (health bar, hotbar, etc.) for screenshots")]
	public static bool hud = true;

	[ClientVar(Saved = true, Help = "(Generated) When enabled, the chat window is displayed; also gated by global.canChat")]
	public static bool chat = true;

	[ClientVar(Saved = true, Help = "(Generated) When enabled, shows the Facepunch/Rust branding watermark on screen")]
	public static bool branding = true;

	[ClientVar(Saved = true, Help = "Compass display mode: 0 = hidden, 1 = always visible, 2 = visible whilst Compass keybind is held, 3 = visible when Compass keybind is toggled")]
	public static int compass = 1;

	[ClientVar(Saved = true, Help = "(Generated) When enabled, activates the depth-of-field post-processing effect, blurring objects outside the focal distance")]
	public static bool dof = false;

	private static float _dof_aper = 12f;

	[ClientVar(Saved = true, Help = "(Generated) Depth-of-field blur intensity multiplier; higher values produce a stronger blur on out-of-focus areas")]
	public static float dof_blur = 1f;

	[ClientVar(Saved = true, Help = "0 = auto 1 = manual 2 = dynamic based on target")]
	public static int dof_mode = 0;

	[ClientVar(Saved = true, Help = "distance from camera to focus on")]
	public static float dof_focus_dist = 10f;

	[ClientVar(Saved = true, Help = "(Generated) Time in seconds for the depth-of-field focus distance to lerp to a new target when auto or dynamic mode is active")]
	public static float dof_focus_time = 0.2f;

	[ClientVar(Saved = true, ClientAdmin = true, Help = "(Generated) Admin/cinematic: anamorphic squeeze factor applied to DoF bokeh shapes; 0 = circular, positive values = oval/anamorphic")]
	public static float dof_squeeze = 0f;

	[ClientVar(Saved = true, ClientAdmin = true, Help = "(Generated) Admin/cinematic: barrel distortion amount applied to the depth-of-field effect")]
	public static float dof_barrel = 0f;

	[ClientVar(Saved = true, ClientAdmin = true, Help = "Admin/cinematic: swirly bokeh amount from 0 to 2; out of focus highlights stretch into rings around a sharp screen centre")]
	public static float dof_swirl = 0f;

	[ClientVar(Saved = true, ClientAdmin = true, Help = "(Generated) Admin/cinematic: when enabled, draws a debug overlay showing the depth buffer and circle of confusion for DoF tuning")]
	public static bool dof_debug = false;

	[ClientVar(Saved = true, Help = "Goes from 0 - 3, higher = more dof samples but slower perf")]
	public static int dof_kernel_count = 0;

	public static BaseEntity dof_focus_target_entity = null;

	[ClientVar(Saved = true, Help = "Whether to scale vm models with fov")]
	public static bool vm_fov_scale = true;

	[ClientVar(Saved = true, Help = "FLips viewmodels horizontally (for left handed players)")]
	public static bool vm_horizontal_flip = false;

	private static float _uiscale = 1f;

	private static int _anisotropic = 1;

	private static int _parallax = 0;

	[ClientVar(Help = "Represents the number of vertical syncs that should pass between each frame. An integer in the range of 0-4. ", Saved = true)]
	public static int vsync
	{
		get
		{
			return QualitySettings.vSyncCount;
		}
		set
		{
			QualitySettings.vSyncCount = Mathf.Clamp(value, 0, 4);
		}
	}

	[ClientVar(Saved = true, Help = "0 = off, 1 = vsync, 2 = frame pacing, vsync with less input delay")]
	public static int vsyncmode
	{
		get
		{
			return chosenVsyncMode;
		}
		set
		{
			chosenVsyncMode = Mathf.Clamp(value, 0, 2);
			ApplyVsyncMode();
		}
	}

	[ClientVar(Saved = true, Help = "Global illumination: 1 = low, 2 = medium, 3 = high")]
	public static int giquality
	{
		get
		{
			return chosenGiQuality;
		}
		set
		{
			chosenGiQuality = Mathf.Clamp(value, 1, 3);
		}
	}

	[ClientVar(Saved = true, Help = "(Generated) Maximum number of lights that can cast real-time shadows simultaneously; clamped to a minimum of 1; higher values improve shadow coverage at GPU cost")]
	public static int shadowlights
	{
		get
		{
			return _shadowlights;
		}
		set
		{
			_shadowlights = Mathf.Max(value, 1);
		}
	}

	[ClientVar(DeveloperOnly = true, Help = "(Generated) Developer-only: shadow PCF filtering quality 0-3; higher values use more shadow map samples for softer edges; also updates shadowmode and shader keywords")]
	public static int shadowFilterQuality
	{
		get
		{
			return _shadowFilterQuality;
		}
		set
		{
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Invalid comparison between Unknown and I4
			_shadowFilterQuality = Mathf.Clamp(value, 0, 3);
			shadowmode = _shadowFilterQuality + 1;
			bool flag = (int)SystemInfo.graphicsDeviceType == 17;
			KeywordUtil.EnsureKeywordState("SHADOW_QUALITY_HIGH", !flag && _shadowFilterQuality == 2);
			KeywordUtil.EnsureKeywordState("SHADOW_QUALITY_VERYHIGH", !flag && _shadowFilterQuality == 3);
			Shader.SetGlobalInt(shadowFilterQualityId, _shadowFilterQuality);
		}
	}

	[ClientVar(Saved = true, Help = "(Generated) Camera field of view in degrees, clamped between 70 and 90; higher values provide a wider view but can cause edge distortion")]
	public static float fov
	{
		get
		{
			return _fov;
		}
		set
		{
			_fov = Mathf.Clamp(value, 70f, 90f);
		}
	}

	[ClientVar(Help = "Global multiplier for the LOD's switching distance. A larger value leads to a longer view distance before a lower resolution LOD is picked.", Saved = true)]
	public static float lodBias
	{
		get
		{
			return QualitySettings.lodBias;
		}
		set
		{
			QualitySettings.lodBias = Mathf.Clamp(value, 0.5f, 5f);
		}
	}

	[ClientVar(Saved = true, Help = "(Generated) Depth-of-field aperture (f-stop); lower values produce a shallower depth of field with more background blur")]
	public static float dof_aper
	{
		get
		{
			return _dof_aper;
		}
		set
		{
			_dof_aper = Mathf.Clamp(value, 1f, 32f);
		}
	}

	[ClientVar(Saved = true, Help = "(Generated) UI scale multiplier clamped between 0.5 and 1.0; lower values shrink all UI elements to fit more on screen")]
	public static float uiscale
	{
		get
		{
			return _uiscale;
		}
		set
		{
			_uiscale = Mathf.Clamp(value, 0.5f, 1f);
		}
	}

	[ClientVar(Saved = true, Help = "(Generated) Anisotropic filtering level 1-16; higher values improve texture sharpness at oblique angles at a minor GPU cost; 1 = disabled")]
	public static int af
	{
		get
		{
			return _anisotropic;
		}
		set
		{
			value = Mathf.Clamp(value, 1, 16);
			Texture.SetGlobalAnisotropicFilteringLimits(1, value);
			if (value <= 1)
			{
				Texture.anisotropicFiltering = (AnisotropicFiltering)0;
			}
			if (value > 1)
			{
				Texture.anisotropicFiltering = (AnisotropicFiltering)1;
			}
			_anisotropic = value;
		}
	}

	[ClientVar(Saved = true, Help = "(Generated) Terrain parallax mapping mode: 0 = off, 1 = parallax offset, 2 = parallax occlusion; higher modes improve terrain depth at GPU cost")]
	public static int parallax
	{
		get
		{
			return _parallax;
		}
		set
		{
			switch (value)
			{
			default:
				Shader.DisableKeyword("TERRAIN_PARALLAX_OFFSET");
				Shader.DisableKeyword("TERRAIN_PARALLAX_OCCLUSION");
				break;
			case 1:
				Shader.EnableKeyword("TERRAIN_PARALLAX_OFFSET");
				Shader.DisableKeyword("TERRAIN_PARALLAX_OCCLUSION");
				break;
			case 2:
				Shader.DisableKeyword("TERRAIN_PARALLAX_OFFSET");
				Shader.EnableKeyword("TERRAIN_PARALLAX_OCCLUSION");
				break;
			}
			_parallax = value;
		}
	}

	[ClientVar(ClientAdmin = true, Help = "(Generated) When enabled, Steam Workshop skins are applied to items; disable to revert all items to default appearance")]
	public static bool itemskins
	{
		get
		{
			return WorkshopSkin.AllowApply;
		}
		set
		{
			WorkshopSkin.AllowApply = value;
		}
	}

	[ClientVar(Help = "(Generated) When enabled, unreferenced workshop skin assets are unloaded from memory after the unload delay elapses")]
	public static bool itemskinunload
	{
		get
		{
			return WorkshopSkin.AllowUnload;
		}
		set
		{
			WorkshopSkin.AllowUnload = value;
		}
	}

	[ClientVar(Help = "The time in seconds before a unreferenced skin is unloaded.")]
	public static float itemskinunloaddelay
	{
		get
		{
			return WorkshopSkin.UnloadDelay;
		}
		set
		{
			WorkshopSkin.UnloadDelay = value;
		}
	}

	[ClientVar(ClientAdmin = true, Help = "(Generated) Timeout in seconds before a workshop skin download is considered failed and abandoned")]
	public static float itemskintimeout
	{
		get
		{
			return WorkshopSkin.DownloadTimeout;
		}
		set
		{
			WorkshopSkin.DownloadTimeout = value;
		}
	}

	public static void ApplyVsyncMode()
	{
	}

	[ClientVar(ClientAdmin = true, Help = "(Generated) Sets a player or entity as the live depth-of-field focus target by name/entity ID; the DoF focus distance tracks the target while set")]
	public static void dof_focus_target(Arg arg)
	{
	}

	[ClientVar(Help = "(Generated) Adjusts the current manual depth-of-field focus distance by the given amount in metres; negative values bring focus closer")]
	public static void dof_nudge(Arg arg)
	{
		float num = arg.GetFloat(0);
		dof_focus_dist += num;
		if (dof_focus_dist < 0f)
		{
			dof_focus_dist = 0f;
		}
	}
}
