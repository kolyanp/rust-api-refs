using UnityEngine;
using UnityEngine.Serialization;

public class OverrideAnimationSubSystem : AnimationSubSystem
{
	[FormerlySerializedAs("TelephoneIdleClip")]
	[SerializeField]
	private AnimationClip ClipToPlay;

	[Tooltip("Hold the first pose while retaining the normal subsystem fades.")]
	[SerializeField]
	private bool HoldPose;
}
