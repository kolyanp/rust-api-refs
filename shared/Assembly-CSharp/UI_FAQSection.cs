using Facepunch.Flexbox;
using Rust.UI;
using UnityEngine;

public class UI_FAQSection : BaseMonoBehaviour
{
	[SerializeField]
	private RustButton toggleButton;

	[SerializeField]
	private RustIcon buttonIcon;

	[SerializeField]
	private FlexElement answerContainer;

	[SerializeField]
	private RustFlexText answerText;

	[SerializeField]
	private float animationDuration = 0.2f;
}
