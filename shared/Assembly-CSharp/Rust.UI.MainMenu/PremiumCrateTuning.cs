using System;
using UnityEngine;

namespace Rust.UI.MainMenu;

[Serializable]
public class PremiumCrateTuning
{
	[Header("Intro")]
	public float fadeIn = 0.4f;

	[Header("Reveal")]
	[Tooltip("The black the video ends on clearing")]
	public float revealFade = 0.5f;

	[Tooltip("Until the latches can be clicked")]
	public float revealDuration = 2f;

	public float revealDamping = 0.8f;

	public float revealFrequency = 2.5f;

	[Tooltip("Metres closer to the crate the camera starts")]
	public float revealCloser = 3f;

	[Tooltip("Metres higher the camera starts")]
	public float revealRise = 0.3f;

	[Tooltip("Degrees the camera starts swung round the crate")]
	public float revealTurn = -15f;

	public float stageLightDim = 0.2f;

	public float stageLightSettleRate = 1.5f;

	public float hintFade = 0.4f;

	[Tooltip("Seconds to fade in once the camera settles")]
	public float backdropFade = 1f;

	[Header("Idle")]
	public float swayAngle = 3f;

	public float swaySpeed = 0.6f;

	[Tooltip("Degrees of handheld wobble")]
	public float cameraNoise = 0.4f;

	public float cameraNoiseSpeed = 0.5f;

	public float latchRingPulse = 0.12f;

	public float latchRingPulseSpeed = 5f;

	public float latchRingFadeIn = 0.3f;

	public float latchRingFadeOut = 0.15f;

	[Header("Latches")]
	public float latchOpenAngle = 80f;

	[Tooltip("Further and the side latches go through the crate")]
	public float sideLatchOpenAngle = 55f;

	public float latchKick = 6f;

	public float latchDamping = 0.35f;

	public float latchFrequency = 12f;

	[Tooltip("Speed a latch keeps bouncing off the crate")]
	public float latchBounce = 0.4f;

	public float latchRock = 9f;

	public float missRattle = 5f;

	[Tooltip("Degrees the crate rocks per unit of rock")]
	public float rockAngle = 2.5f;

	public float rockDamping = 0.3f;

	public float rockFrequency = 9f;

	public float sideLatchInterval = 0.12f;

	[Tooltip("Pause after the last side latch before the shaking")]
	public float sideLatchSettle = 0.35f;

	[Header("Shake")]
	public float shakeDuration = 1.6f;

	public float shakeStart = 1f;

	public float shakeGrowth = 2f;

	[Tooltip("Degrees the crate shakes per unit of shake")]
	public float shakeAngle = 3f;

	public float shakeSpeed = 23f;

	public float shakeGlowStart = 0.4f;

	public float shakeGlowGrowth = 0.4f;

	public float lidRattleLift = 0.01f;

	public float lidRattle = 0.06f;

	public float lidRattleSpeed = 15f;

	[Header("Lid")]
	public float lidOpenAngle = 115f;

	public float lidKick = 9f;

	public float lidDamping = 0.45f;

	public float lidFrequency = 7f;

	[Header("Burst")]
	public float burstRock = 12f;

	[Tooltip("Below zero swings the latches towards shut")]
	public float burstLatchSwing = -6f;

	[Tooltip("0 to 1, how out of step the latches move")]
	public float burstLatchVariation = 0.4f;

	public float burstStageFlash = 1.4f;

	public int burstSparkles = 40;

	public float glowRate = 3f;

	[Tooltip("How much the light out of the open crate brightens the floor")]
	public float floorSpill = 0.6f;

	[Header("Burst camera")]
	[Tooltip("Below zero pulls the camera back")]
	public float cameraPush = -0.6f;

	public float pushKick = 3f;

	public float pushDamping = 0.7f;

	public float pushFrequency = 2.5f;

	[Tooltip("Degrees the camera looks up with the lid")]
	public float burstLookUp = 5f;

	public float burstRise = 0.15f;

	public float burstLookDamping = 0.5f;

	public float burstLookFrequency = 16f;

	[Header("Beams")]
	public float beamLength = 4f;

	public float beamKick = 10f;

	public float beamDamping = 0.5f;

	public float beamFrequency = 5f;

	[Tooltip("Degrees a second")]
	public float beamSpin = 25f;

	[Header("Burst glow and rays")]
	[Tooltip("Above the middle of the crate")]
	public float openingHeight = 0.3f;

	public float flashRise = 0.08f;

	public float flashSettle = 0.6f;

	public float flashRest = 0.35f;

	public float glowStartSize = 0.5f;

	public float glowSize = 2f;

	public float glowGrowTime = 0.35f;

	public float raysSize = 4f;

	[Tooltip("Share of the rays' height fading in from the crate")]
	public float raysFade = 0.45f;

	public float raysGrowTime = 0.6f;

	public float raysSway = 5f;

	public float raysSwaySpeed = 0.8f;

	[Header("Floor ring")]
	public float ringDuration = 0.9f;

	public float ringStartSize = 1.5f;

	public float ringEndSize = 9f;

	[Header("Results")]
	public float resultsDelay = 1.8f;

	[Tooltip("Seconds for the white to grow out of the crate's opening and fill the screen")]
	public float resultsFlash = 0.35f;

	[Tooltip("Seconds to fade in, short so it's seen in the opening's shape before it grows")]
	public float resultsFlashFadeIn = 0.08f;

	[Tooltip("How solid it fades in to, the whiteout fills the rest")]
	public float resultsFlashOpacity = 0.5f;

	[Tooltip("Times the opening's size it starts at, as its glow fades out well inside its edge")]
	public float resultsFlashStartSize = 2f;

	[Tooltip("Screen heights tall the oval it grows into, well past the corners so its soft edge stays off screen")]
	public float resultsFlashEndSize = 4f;

	[Tooltip("Width over height of that oval")]
	public float resultsFlashAspect = 1.8f;

	[Tooltip("Colour it starts at, like the crate's burst glow, turning white as it grows")]
	public Color resultsFlashTint = new Color(1f, 0.8f, 0.5f, 1f);

	[Tooltip("Share of the flash, at its end, where the whole screen fades to white")]
	public float resultsFlashFill = 0.5f;

	[Tooltip("Lets the checkout results' intro cover the menu under the white")]
	public float resultsHold = 1f;

	public float resultsFade = 0.6f;

	public PremiumCrateTuning()
	{
		//IL_03e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ea: Unknown result type (might be due to invalid IL or missing references)
	}
}
