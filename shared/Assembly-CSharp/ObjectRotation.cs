using UnityEngine;

public class ObjectRotation : MonoBehaviour
{
	public Camera cam;

	public bool ignoreNeedsKeyboard = true;

	public Transform panTransform;

	public bool DuckToLockToYaw;

	[Tooltip("Off where Alt already means something else to the tool being used, like sculpting's carve/add swap")]
	public bool AltLeftDragOrbits = true;

	public Vector2 zoomClamp = new Vector2(10f, 90f);

	public ObjectRotation()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
	}
}
