using UnityEngine;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

[RequireComponent(typeof(Graphic))]
public class UI_CharacterPreviewInput : FacepunchBehaviour
{
	[SerializeField]
	private UI_CharacterPreview preview;

	[SerializeField]
	private UI_CharacterCustomization page;
}
