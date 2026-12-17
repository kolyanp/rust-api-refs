using UnityEngine;

public class ReskinEffect : MonoBehaviour
{
	public ParticleSystem TargetSystem;

	[Tooltip("Entities at least this many metres across get full size puffs, smaller ones get puffs scaled down by their size")]
	public float fullPuffSizeAt = 1.5f;
}
