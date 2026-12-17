using UnityEngine;

public class Attachment : MonoBehaviour, IViewModeChanged
{
	public BurstClothHitBoxCollision BurstClothController;

	public SimpleAttachmentRotator SimpleRotator;

	[Tooltip("Scales the emission of this charm's materials on third person weapons, for glows that read brighter there than in first person")]
	[Range(0f, 1f)]
	public float WorldEmissionScale = 1f;
}
