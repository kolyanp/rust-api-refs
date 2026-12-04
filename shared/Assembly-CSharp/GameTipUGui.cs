using System;
using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public class GameTipUGui : SingletonComponent<GameTipUGui>
{
	[Serializable]
	public struct Theme
	{
		public GameTip.Styles style;

		public Icons Icon;

		public Color BackgroundColor;

		public Color ForegroundColor;

		public float duration;

		public float fadeTime;

		public bool bump;
	}

	public Canvas canvas;

	public CanvasGroup canvasGroup;

	public RustIcon icon;

	public Image background;

	public RustText text;

	public Theme[] themes;

	protected override void Awake()
	{
		base.Awake();
	}
}
