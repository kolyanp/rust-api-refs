using Rust.UI.MainMenu;
using UnityEngine;

public class UI_PremiumFAQModal : UI_Window
{
	[Space]
	[SerializeField]
	private string websiteUrl;

	[SerializeField]
	private UI_FAQSection[] sections;
}
