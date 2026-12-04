using Facepunch.Flexbox;
using Rust.UI;
using UnityEngine;

public class ChangeSignText : BasePaintingDialog
{
	public GameObject chatToggleButton;

	public RustButton easelButton;

	[Header("Layout")]
	public FlexElement rootElement;

	public FlexElement bodyElement;

	public FlexElement controlsElement;

	public FlexElement floatElement;
}
