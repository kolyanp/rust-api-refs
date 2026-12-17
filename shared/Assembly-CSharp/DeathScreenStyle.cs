using System;
using Rust;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/UI/Death Screen Style")]
public class DeathScreenStyle : ScriptableObject
{
	[Serializable]
	public struct DamageDisplay
	{
		public DamageType ForType;

		public string Display;

		public Sprite DamageSprite;
	}

	[Serializable]
	public struct GenericStat
	{
		public string statKey;

		public Sprite statSprite;

		public Phrase displayPhrase;
	}

	public DamageDisplay[] DamageDisplays;

	public GenericStat[] ResourceStats;

	public GenericStat[] MiscStats;

	public Texture2D StreamerModeAvatar;
}
