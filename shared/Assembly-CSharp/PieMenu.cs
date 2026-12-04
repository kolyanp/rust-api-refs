using System;
using Rust.UI;
using UnityEngine;

public static class PieMenu
{
	[Serializable]
	public class MenuOption
	{
		public struct ColorMode
		{
			public enum PieMenuSpriteColorOption
			{
				CustomColor,
				SpriteColor
			}

			public PieMenuSpriteColorOption Mode;

			public Color CustomColor;
		}

		public Phrase name;

		public Phrase desc;

		public string requirements;

		public Sprite sprite;

		public Icons rustIcon;

		public bool disabled;

		public int order;

		[NonSerialized]
		public ColorMode? overrideColorMode;

		public bool showOverlay;

		public float time;

		[NonSerialized]
		public BasePlayer.PingType? showTutorialHighlight;

		public float sizeRatio = 1f;

		public float iconScale = 1f;

		[NonSerialized]
		public Action<BasePlayer> action;

		[NonSerialized]
		public Action<BasePlayer> actionDisabled;

		[NonSerialized]
		public Action<BasePlayer> actionPrev;

		[NonSerialized]
		public Action<BasePlayer> actionNext;

		[NonSerialized]
		public PieOption option;

		[NonSerialized]
		public bool selected;

		[NonSerialized]
		public bool allowMerge;
	}
}
