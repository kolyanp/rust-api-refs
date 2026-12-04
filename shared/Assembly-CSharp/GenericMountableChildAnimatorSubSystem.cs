using UnityEngine;

public class GenericMountableChildAnimatorSubSystem : ChildAnimatorSubSystem
{
	[Tooltip("Used instead of Mask while the player is handcuffed so the cuffed arms keep their own pose, leave empty to ignore")]
	[SerializeField]
	private AvatarMask RestrainedMask;
}
