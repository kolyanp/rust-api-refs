using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Eye Colour Collection")]
public class EyeColourCollection : ScriptableObject
{
	[Serializable]
	public struct EyeColour
	{
		public string Name;

		[Tooltip("Multiplies the brown iris in the eye texture, whose alpha masks it. Go above 1 to pull other colours out of the brown")]
		[ColorUsage(false, true)]
		public Color Tint;
	}

	[Tooltip("The SteamID picks one evenly, so list a colour twice to make it more common")]
	public EyeColour[] Colours;

	public Color Get(float eyeNumber)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if (Colours == null || Colours.Length == 0)
		{
			return Color.white;
		}
		return Colours[Mathf.Clamp(Mathf.FloorToInt(eyeNumber * (float)Colours.Length), 0, Colours.Length - 1)].Tint;
	}
}
