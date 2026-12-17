using System;
using UnityEngine;

public class SculptableRockViewmodel : MonoBehaviour, IViewmodelComponent, ISculptableRockDisplay
{
	[Serializable]
	public struct Hand
	{
		public Transform UpperArm;

		public Transform Forearm;

		public Transform Wrist;

		public Finger[] Fingers;
	}

	[Serializable]
	public struct Finger
	{
		public Transform Knuckle;

		public Transform Middle;

		public Transform Last;

		[Tooltip("The local axis all three joints turn about to curl the finger towards the palm")]
		public Vector3 Hinge;

		[Tooltip("How far each joint may curl past the animated pose, in degrees: knuckle, middle, last")]
		public Vector3 MaxCurl;
	}

	[SerializeField]
	private MeshFilter rockMeshFilter;

	[SerializeField]
	private Hand[] hands;

	private MeshFilter[] rockLodFilters;

	MeshFilter[] ISculptableRockDisplay.LodFilters
	{
		get
		{
			MeshFilter[] array = rockLodFilters;
			if (array == null)
			{
				MeshFilter[] array2 = new MeshFilter[1] { rockMeshFilter };
				MeshFilter[] array3 = array2;
				rockLodFilters = array2;
				array = array3;
			}
			return array;
		}
	}

	LODGroup ISculptableRockDisplay.LodGroup => null;

	bool ISculptableRockDisplay.InWorldSpace => false;

	void ISculptableRockDisplay.OnCarveShown()
	{
	}
}
