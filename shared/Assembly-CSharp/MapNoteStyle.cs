using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/UI/Map Note Style")]
public class MapNoteStyle : ScriptableObject
{
	[Serializable]
	public struct NoteIcon
	{
		public Sprite Inner;

		public Sprite Ring;
	}

	public NoteIcon[] Icons;

	public Sprite PingRing;

	public Color[] Colours;
}
