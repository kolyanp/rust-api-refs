using Rust.UI;
using UnityEngine;

public class MissionsHUDUGui : SingletonComponent<MissionsHUDUGui>
{
	public SoundDefinition listComplete;

	public SoundDefinition itemComplete;

	public SoundDefinition popup;

	public Canvas Canvas;

	public RustText titleText;

	public GameObject timerObject;

	public RustText timerText;
}
