using UnityEngine;

public class ChildAnimatorSubSystem : AnimationSubSystem
{
	[SerializeField]
	protected RuntimeAnimatorController ChildController;

	[SerializeField]
	[Range(0f, 1f)]
	protected float Weight;

	[Tooltip("Weight the controller starts at before fading in, just above zero lets animation events on its first frame fire")]
	[SerializeField]
	[Range(0f, 1f)]
	protected float InitialWeight;
}
