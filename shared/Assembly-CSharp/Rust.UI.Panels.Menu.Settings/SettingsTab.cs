using System;

namespace Rust.UI.Panels.Menu.Settings;

[Serializable]
public sealed class SettingsTab
{
	public string name;

	public bool hidden;

	public Phrase title;

	public Icons icon;

	public SettingsTabContent content;

	public SettingsSection[] sections = Array.Empty<SettingsSection>();
}
