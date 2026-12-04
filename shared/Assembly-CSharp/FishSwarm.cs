using System;
using UnityEngine;

public class FishSwarm : MonoBehaviour, IClientComponent
{
	public FishShoal.FishType[] fishTypes;

	[NonSerialized]
	public FishShoal[] fishShoals;
}
