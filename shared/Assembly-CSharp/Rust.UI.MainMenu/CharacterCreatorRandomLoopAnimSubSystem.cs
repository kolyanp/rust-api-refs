using UnityEngine;

namespace Rust.UI.MainMenu;

public class CharacterCreatorRandomLoopAnimSubSystem : RandomLoopAnimSubSystem
{
	[Tooltip("Played between the other idles. Must also be in Idle Clips.")]
	[SerializeField]
	private AnimationClip restClip;
}
