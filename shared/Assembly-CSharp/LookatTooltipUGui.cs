using System;
using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public class LookatTooltipUGui : MonoBehaviour
{
	[NonSerialized]
	public BaseEntity currentlyLookingAt;

	public RustText textLabel;

	public RustText moreOptionsLabel;

	public Image icon;

	public Image bindingGlyph;

	public BindingPrompt moreOptionsHint;

	public BindingPrompt bindingPrompt;

	public Phrase moreOptionsDefaultPhrase;

	public CanvasGroup canvasGroup;

	public CanvasGroup infoGroup;

	public CanvasGroup minimiseGroup;
}
