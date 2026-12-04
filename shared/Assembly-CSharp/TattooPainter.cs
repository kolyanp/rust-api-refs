using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public class TattooPainter : BasePaintingDialog
{
	public Toggle restoreToggle;

	[Tooltip("Hidden/Rust/TattooAge, referenced here so it ships with the dialog")]
	public Shader tattooAgeShader;

	public SoundDefinition gunLoopDef;

	[Tooltip("Asks whether to save when closing with unsaved changes")]
	public GameObject unsavedChangesPopup;

	[Tooltip("Shown when a save is refused because the tattoo is too big for the server to take")]
	public GameObject tooLargePopup;

	[Tooltip("Stays up for as long as the tattoo is too big to save")]
	public GameObject tooLargeWarning;

	[Tooltip("Disabled for as long as the tattoo is too big to save")]
	public RustButton[] saveButtons;
}
