using UnityEngine;

public class ObjectRotation : MonoBehaviour
{
	public Camera cam;

	public bool ignoreNeedsKeyboard = true;

	public Transform panTransform;

	public bool DuckToLockToYaw;

	public Vector2 zoomClamp = new Vector2(10f, 90f);

	public ObjectRotation()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
	}
}
