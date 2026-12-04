using UnityEngine;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_CharacterPreview : MonoBehaviour
{
	private const float MaxSwapStep = 1f / 30f;

	private const float FocusSettleTime = 0.75f;

	[SerializeField]
	private CharacterStage stage;

	[SerializeField]
	private RawImage targetImage;

	[Tooltip("Optional fixed render bounds, so animating the display does not recreate the render texture.")]
	[SerializeField]
	private RectTransform renderSizeReference;

	[SerializeField]
	private CharacterShotSettings shotSettings;

	[SerializeField]
	private float dragSpeed = 0.12f;

	[SerializeField]
	private float framePadding = 1f;

	[Header("Orbit")]
	[Tooltip("Degrees of pitch per pixel of vertical drag.")]
	[SerializeField]
	private float pitchSpeed = 0.1f;

	[SerializeField]
	private float minPitch = -60f;

	[SerializeField]
	private float maxPitch = 80f;

	[Tooltip("Swings the camera round when a tab changes the framing, and settles it once a drag has coasted to a stop")]
	[SerializeField]
	private SpringSettings turnSpring = new SpringSettings(0.75f, 10f);

	[Tooltip("Follows the cursor while dragging and coasting")]
	[SerializeField]
	private SpringSettings dragSpring = new SpringSettings(1f, 18f);

	[Tooltip("Zoom, focus point and FOV. Damping below 1 would overshoot the zoom into the scenery")]
	[SerializeField]
	private SpringSettings framingSpring = new SpringSettings(1f, 12f);

	[Tooltip("How quickly a released drag coasts to a stop. Higher stops sooner.")]
	[SerializeField]
	private float spinDrag = 6f;

	[Header("Zoom")]
	[SerializeField]
	private float minZoomDistance = 0.28f;

	[Tooltip("0 fits the whole body.")]
	[SerializeField]
	private float maxZoomDistance = 2.4f;

	[Tooltip("Fraction of the current distance per scroll notch.")]
	[SerializeField]
	private float zoomSpeed = 0.12f;

	[Tooltip("Camera height range (stage-local) when the stage has scenery, keeping it between the floor and the joists.")]
	[SerializeField]
	private float sceneryFloorHeight = 0.15f;

	[SerializeField]
	private float sceneryCeilingHeight = 2.4f;

	[Tooltip("Radius kept clear of scenery by pulling the camera towards the focus. 0 disables it.")]
	[SerializeField]
	private float sceneryClearance = 0.12f;

	[Tooltip("How quickly the camera eases back out after clearing a wall. Moving in is immediate. 0 = instant.")]
	[SerializeField]
	private float sceneryClipSpeed = 8f;

	[Header("Intro")]
	[Tooltip("Yaw the camera starts at when the page opens, swinging round to the front. 0 disables it.")]
	[SerializeField]
	private float introYaw = -70f;

	[SerializeField]
	private SpringSettings introSpring = new SpringSettings(0.8f, 7f);

	[Header("Punch")]
	[Tooltip("Degrees the FOV narrows by when the full kit preview is toggled. 0 disables it.")]
	[SerializeField]
	private float punchFov = 0.75f;

	[SerializeField]
	private SpringSettings punchSpring = new SpringSettings(0.9f, 20f);

	[Tooltip("Degrees the FOV springs in by when changes are locked in. 0 disables it.")]
	[SerializeField]
	private float savedSpringFov = 1f;

	[SerializeField]
	private SpringSettings savedSpring = new SpringSettings(0.35f, 25f);

	[Header("Parts")]
	[Tooltip("Brightens the model part under the cursor, which opens its tab when clicked. Alpha scales it.")]
	[SerializeField]
	private Color partHighlight = Color.white;

	[Header("Swap")]
	[Tooltip("Seconds the preview takes to dip to black before swapping characters. 0 swaps instantly.")]
	[SerializeField]
	private float swapDipDuration = 0.12f;

	[SerializeField]
	private float swapHoldDuration = 0.1f;

	[SerializeField]
	private float swapSettleDuration = 0.35f;

	[SerializeField]
	private float swapZoom = 1.04f;

	[Tooltip("Settles the zoom as the new character comes up")]
	[SerializeField]
	private SpringSettings swapSpring = new SpringSettings(0.6f, 12f);

	[Header("Animation")]
	[SerializeField]
	private CharacterCreatorRandomLoopAnimSubSystem idleLoop;

	[Tooltip("Used instead of idleLoop below closeUpDistance.")]
	[SerializeField]
	private AnimationSubSystem calmIdleLoop;

	[Tooltip("Focus distances below this count as a close-up: no reactions, calm idle only.")]
	[SerializeField]
	private float closeUpDistance = 1f;

	[Tooltip("Idle and reaction clips skipped while a tab frames the head, e.g. big turns that swing the face out of shot.")]
	[SerializeField]
	private AnimationClip[] headExcludedClips;

	[Tooltip("Minimum camera distance for large reactions, except when changing body type.")]
	[SerializeField]
	private float reactionDistance = 1.5f;

	[Tooltip("Played when an option is picked - the react_* clips.")]
	[SerializeField]
	private CharacterCreatorOneShotAnimationSubSystem reactionAnims;

	[Tooltip("How far through a reaction (0-1) another pick may replace it. Before that the current reaction plays on, as replacing it cuts it off.")]
	[SerializeField]
	private float reactionReplaceAfter = 0.8f;

	[Tooltip("Played once as the page opens - intro_step.")]
	[SerializeField]
	private OneShotAnimationSubSystem introAnim;

	[Tooltip("Played after longIdleDelay of no interaction - the sit-down idle.")]
	[SerializeField]
	private OneShotAnimationSubSystem longIdleAnim;

	[Tooltip("Seconds untouched before longIdleAnim plays. 0 disables it.")]
	[SerializeField]
	private float longIdleDelay = 150f;

	public UI_CharacterPreview()
	{
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
	}
}
