using System;
using UnityEngine;

public class ShaderWarmupList : ScriptableObject
{
	[Serializable]
	public struct Entry
	{
		public Shader shader;

		public string[] keywords;

		public int renderQueue;

		public bool instancing;

		public string[] disabledPasses;
	}

	public const string AssetPath = "Assets/Content/Shaders/ShaderWarmupList.asset";

	public Entry[] entries;
}
