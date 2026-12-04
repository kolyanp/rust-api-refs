using System;

namespace Rust.UI.Panels.Menu.Settings;

[Serializable]
public sealed class SettingsSection
{
	public Phrase title;

	public Icons icon;

	public Tweak[] tweaks = Array.Empty<Tweak>();
}
