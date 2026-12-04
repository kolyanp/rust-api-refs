using System;
using UnityEngine;

namespace Rust.UI.Panels.Menu.Settings;

public sealed class GameSettings : ScriptableObject
{
	public const string AssetPath = "Assets/bundled/Prefabs/ui/menu2/_pages/Settings/GameSettings.asset";

	public SettingsTab[] tabs = Array.Empty<SettingsTab>();
}
