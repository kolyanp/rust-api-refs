using System;
using UnityEngine;

public class WearableSpeechBone : MonoBehaviour, IClientComponent
{
	[Serializable]
	public struct Pose
	{
		public Vector3 Position;

		public Vector3 Rotation;
	}

	[Tooltip("Local position and rotation while the wearer is quiet")]
	public Pose Quiet;

	[Tooltip("Local position and rotation while the wearer is speaking")]
	public Pose Speaking;

	[Tooltip("Voice volume that opens it, from 0 to 1")]
	[Range(0f, 1f)]
	public float OpenThreshold = 0.15f;

	[Tooltip("Voice volume it has to drop below to close, kept under the open threshold so it doesn't chatter")]
	[Range(0f, 1f)]
	public float CloseThreshold = 0.08f;

	[Tooltip("Shortest time it stays open, so each syllable gives one clean snap")]
	public float MinOpenTime = 0.08f;

	[Tooltip("Reacts up to this many seconds late, picked again for every open and close, so bones move out of step and a bit rickety")]
	[Range(0f, 0.25f)]
	public float RandomDelay;

	[Tooltip("Damping below 1 overshoots each end and bounces back")]
	public SpringSettings Spring = new SpringSettings(0.3f, 30f);

	[Tooltip("Played as it shuts")]
	public SoundDefinition CloseSound;
}
