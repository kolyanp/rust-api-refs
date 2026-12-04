using System;
using UnityEngine;
using VLB;

public class PremiumCrateModel : MonoBehaviour
{
	[Serializable]
	private struct Latch
	{
		public Transform bone;

		[Tooltip("In the crate's space")]
		public Vector3 hingeAxis;
	}

	[SerializeField]
	private Camera cam;

	[SerializeField]
	private Transform crate;

	[SerializeField]
	private Transform lid;

	[SerializeField]
	private Latch[] frontLatches;

	[SerializeField]
	private Latch[] sideLatches;

	[Header("Light")]
	[SerializeField]
	private Transform beamPivot;

	[SerializeField]
	private VolumetricLightBeam[] beams;

	[SerializeField]
	private Light innerLight;

	[SerializeField]
	private MeshRenderer innerGlow;

	[SerializeField]
	private ParticleSystem embers;

	[SerializeField]
	private Light[] stageLights;

	[SerializeField]
	private MeshRenderer floor;

	[Header("Burst")]
	[SerializeField]
	private MeshRenderer floorRing;

	[SerializeField]
	private MeshRenderer burstGlow;

	[SerializeField]
	private MeshRenderer burstRays;
}
