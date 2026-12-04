using UnityEngine;
using UnityEngine.Rendering;

namespace Rust.UI.MainMenu;

public class CharacterStage : MonoBehaviour
{
	public const string PrefabPath = "assets/bundled/prefabs/ui/menu2/_pages/character creator/characterstage.prefab";

	public const string IconPrefabPath = "assets/bundled/prefabs/ui/menu2/_pages/character creator/charactericonstage.prefab";

	private const string PlayerModelPrefab = "assets/prefabs/player/player_model.prefab";

	private const string DefaultSpotCookie = "ShadowCaching/DefaultUnityPointLightCookie";

	[SerializeField]
	private Camera stageCamera;

	[SerializeField]
	private Transform positionParent;

	[SerializeField]
	private Transform modelParent;

	[Tooltip("Room dressing, dust and post volumes. Live preview only - icon renders show the character alone.")]
	[SerializeField]
	private GameObject scenery;

	[Tooltip("The opposite of Scenery: only icon renders get these lights, the live preview never sees them.")]
	[SerializeField]
	private GameObject iconLights;

	[Tooltip("Volume holding the scene depth of field - SetFocusDistance drives its focus.")]
	[SerializeField]
	private Volume sceneVolume;

	[Tooltip("Environment the Rust shaders light the character and room with. Bake the room itself with Rust/Character Creator/Bake Room Reflection while the creator is open in play mode.")]
	[SerializeField]
	private Cubemap reflectionCubemap;

	[Tooltip("How bright the sky reflection reads on skin and eyes. The game derives this from its sky probe.")]
	[Range(0f, 1f)]
	[SerializeField]
	private float reflectionIntensity = 0.3f;

	[Tooltip("Item shortnames the preview's full kit toggle dresses the character in.")]
	[SerializeField]
	private string[] fullKit = new string[3] { "hoodie", "pants", "shoes.boots" };
}
