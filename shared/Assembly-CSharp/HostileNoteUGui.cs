using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public class HostileNoteUGui : MonoBehaviour, IClientComponent
{
	public CanvasGroup warnGroup;

	public CanvasGroup group;

	public CanvasGroup timerGroup;

	public CanvasGroup smallWarning;

	public Text timerText;

	public RustText smallWarningText;

	public Color warnColor;

	public Color hostileColor;

	public float requireDistanceToSafeZone = 200f;
}
