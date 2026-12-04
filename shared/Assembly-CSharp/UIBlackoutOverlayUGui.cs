using System.Collections.Generic;
using UnityEngine;

public class UIBlackoutOverlayUGui : MonoBehaviour
{
	public CanvasGroup group;

	public static Dictionary<UIBlackoutOverlay.blackoutType, UIBlackoutOverlayUGui> instances;

	public UIBlackoutOverlay.blackoutType overlayType = UIBlackoutOverlay.blackoutType.NONE;

	public bool overrideCanvasScaling;

	public float referenceScale = 1f;
}
