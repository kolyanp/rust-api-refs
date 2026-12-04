using UnityEngine;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_PremiumCrateViewer : MonoBehaviour
{
	public enum Stage
	{
		Hidden,
		Revealing,
		Latched,
		Unlatched,
		Shaking,
		Opened
	}

	public SoundDefinition latchSound;

	public SoundDefinition shakeSound;

	public SoundDefinition sideLatchesSound;

	public SoundDefinition riserSound;

	public SoundDefinition reverseRiserSound;

	public SoundDefinition openSound;

	public SoundDefinition shimmerLoopSound;

	public float riserFadeOutTime = 0.15f;

	public float shimmerFadeInTime = 0.5f;

	public float shimmerFadeOutTime = 0.5f;

	[SerializeField]
	private RawImage crateImage;

	[SerializeField]
	private PremiumCrateModel cratePrefab;

	[SerializeField]
	private Graphic latchRingTemplate;

	[SerializeField]
	private PremiumCrateTuning tuning = new PremiumCrateTuning();
}
