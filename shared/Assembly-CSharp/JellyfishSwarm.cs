using System;
using UnityEngine;

public class JellyfishSwarm : MonoBehaviour, IClientComponent
{
	public JellyfishGrouping.JellyfishType[] jellyfishTypes;

	[NonSerialized]
	public JellyfishGrouping[] jellyfishGroupings;
}
