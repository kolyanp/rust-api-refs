using UnityEngine;

namespace Rust.UI.MainMenu;

public class UI_CharacterIconRenderer : MonoBehaviour
{
	public enum IconKind
	{
		BodyType,
		Face,
		Hair,
		FacialHair,
		Eyebrow,
		Slot1,
		Slot2,
		Slot3,
		Underwear
	}

	[Tooltip("Shot framing shared with the baked icon library, so live icons match them.")]
	[SerializeField]
	private CharacterShotSettings shotSettings;

	[Tooltip("Icon size in pixels, before super-sampling.")]
	[SerializeField]
	private int resolution = 128;

	[Range(1f, 4f)]
	[SerializeField]
	private int superSample = 2;
}
