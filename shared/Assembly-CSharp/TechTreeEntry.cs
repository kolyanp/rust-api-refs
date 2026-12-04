using UnityEngine;
using UnityEngine.UI;

public class TechTreeEntry : TechTreeWidget
{
	public RawImage icon;

	public GameObject ableToUnlockBackground;

	public GameObject unlockedBackground;

	public GameObject lockedBackground;

	public GameObject lockOverlay;

	public GameObject selectedBackground;

	public GameObject pathSelectedBorder;

	public GameObject ableToUnlockBorder;

	public GameObject searchMatchBorder;

	public GameObject animationParent;

	public CanvasGroup canvasGroup;

	public Image radialUnlock;

	public float holdTime = 0.5f;
}
