using UnityEngine;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_SettingsTweakColorPalette : UI_SettingsTweakConvar
{
	public Image Swatch;

	public RustButton Opener;

	public RectTransform Dropdown;

	public TextureColorPicker Palette;
}
