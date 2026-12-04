using Rust.UI;
using UnityEngine;

public class UIHUD : SingletonComponent<UIHUD>, IUIScreen
{
	public HudElement Hunger;

	public HudElement Thirst;

	public HudElement Health;

	public HudElement PendingHealth;

	public HudElement VehicleHealth;

	public HudElement AnimalStamina;

	public HudElement AnimalStaminaMax;

	public HudElement ShieldHealth;

	public RectTransform vitalsRect;

	public CanvasGroup healthCanvasGroup;

	public RustIcon VehicleHealthIcon;

	public UIChatUGui chatPanel;

	public RectTransform noticesRect;

	public UICompass CompassWidget;

	public GameObject KeyboardCaptureMode;
}
