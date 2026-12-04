using System;
using UnityEngine;

public class BirdFlockSwarm : MonoBehaviour, IClientComponent
{
	public BirdGrouping.BirdType[] birdTypes;

	[NonSerialized]
	public BirdGrouping[] birdGroupings;
}
