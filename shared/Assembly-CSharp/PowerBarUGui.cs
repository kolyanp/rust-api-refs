using UnityEngine;
using UnityEngine.UI;

public class PowerBarUGui : MonoBehaviour, IGameUIDisconnectCallback
{
	public static PowerBarUGui Instance;

	public Image powerInner;

	public float fullSize;

	public CanvasGroup group;
}
