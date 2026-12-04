using UnityEngine;

[CreateAssetMenu(menuName = "Create/Rust/Skins/Tattoo Stencil Item")]
public class TattooStencilItem : SteamInventoryItem
{
	[Header("Tattoo Stencil")]
	public Texture2D Stencil;

	[Tooltip("Optional, the stencil's _greyscale version for the greyscale toggle")]
	public Texture2D GreyscaleStencil;
}
