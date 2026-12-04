using System;
using UnityEngine;
using UnityEngine.Serialization;

public class SkinViewerTattooPreview : MonoBehaviour, IClientComponent
{
	[Serializable]
	private class Spot
	{
		[Header("Where the tattoo goes")]
		[Tooltip("Falls back to the model root")]
		public string Bone = "l_upperarm";

		[FormerlySerializedAs("FocusOffset")]
		[Tooltip("From the bone, in model space: x its right, y up, z its front")]
		public Vector3 StampOffset;

		[FormerlySerializedAs("Yaw")]
		[Tooltip("Degrees round the character, 0 is its front")]
		public float StampYaw;

		[FormerlySerializedAs("Pitch")]
		[Tooltip("Degrees from above")]
		public float StampPitch;

		[Tooltip("Height on the body, in metres")]
		public float StencilSize = 0.15f;

		public float StencilAngle;

		[Header("How it's shown")]
		[Tooltip("From the bone, in model space")]
		public Vector3 ViewOffset;

		[Tooltip("Degrees turned from the camera, 0 shows its front")]
		public float ViewYaw;

		[Tooltip("Bigger is closer")]
		public float Scale = 1f;
	}

	[Tooltip("One per stencil, in the pack's order")]
	[FormerlySerializedAs("spots")]
	[SerializeField]
	private Spot[] maleSpots;

	[Tooltip("One per stencil, in the pack's order")]
	[SerializeField]
	private Spot[] femaleSpots;

	[Tooltip("Seconds on each tattoo")]
	[SerializeField]
	private float interval = 4f;

	[Tooltip("A player cinematic animation")]
	[SerializeField]
	private string pose = "inventory_idle";
}
