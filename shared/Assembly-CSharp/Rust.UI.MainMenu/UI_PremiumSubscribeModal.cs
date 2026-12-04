using System;
using UnityEngine;

namespace Rust.UI.MainMenu;

public class UI_PremiumSubscribeModal : UI_Window
{
	[Serializable]
	public struct PlanOption
	{
		public string plan;

		public RustButton button;

		public RustText priceText;

		public RustText discountText;
	}

	[Space]
	[SerializeField]
	private Transform itemRowParent;

	[Tooltip("Inactive, copied for each of this month's items")]
	[SerializeField]
	private UI_PremiumSubscribeRow featuredRowTemplate;

	[Tooltip("Inactive, copied for each perk")]
	[SerializeField]
	private UI_PremiumSubscribeRow itemRowTemplate;

	[SerializeField]
	private PlanOption[] plans;

	[SerializeField]
	private GameObject plansGroup;

	[SerializeField]
	private RustText billingText;

	[SerializeField]
	private GameObject loadingOverlay;
}
