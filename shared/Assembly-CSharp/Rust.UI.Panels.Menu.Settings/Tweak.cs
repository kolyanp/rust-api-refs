using System;

namespace Rust.UI.Panels.Menu.Settings;

[Serializable]
public sealed class Tweak
{
	public TweakKind kind;

	public string convar;

	public bool hidden;

	public Phrase label;

	public Phrase tooltip;

	public string tooltipImage;

	public string[] commandsOnChange = Array.Empty<string>();

	public bool waitsForApplyButton;

	public bool inverse;

	public float min;

	public float max = 1f;

	public bool integer;

	public string format = "0.00";

	public Phrase zeroLabel;

	public bool waitsForRelease;

	public RustDropdownOption[] options = Array.Empty<RustDropdownOption>();
}
