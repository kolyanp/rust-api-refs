using System;
using System.Collections.Generic;
using Rust.UI;
using Rust.UI.MainMenu;
using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(-1017)]
public class UI_DeveloperToolsUGui : UI_Window
{
	[Serializable]
	private class Tab
	{
		public RustButton button;

		public GameObjectRef windowPrefab;

		public bool adminOnly;

		public bool allowInDemo;

		public bool sidePanel;

		[NonSerialized]
		public GameObject window;

		[NonSerialized]
		public UI_Window uiWindow;
	}

	public const string DisableDevToolsWarmup = "Facepunch.DisableDevToolsWarmup";

	public static UI_DeveloperToolsUGui Instance;

	[SerializeField]
	private Canvas canvas;

	[SerializeField]
	private GraphicRaycaster raycaster;

	[SerializeField]
	private NeedsCursor needsCursor;

	[SerializeField]
	private NeedsKeyboard needsKeyboard;

	[Space]
	[SerializeField]
	private List<Tab> tabs;

	[SerializeField]
	private RectTransform tabContentParent;

	[Space]
	[SerializeField]
	private Image blurImage;

	[SerializeField]
	private float blurSize;

	[SerializeField]
	private float blurSpread;

	[SerializeField]
	private float consoleBlurSize;

	[SerializeField]
	private float consoleBlurSpread;

	public static bool isOpen
	{
		get
		{
			if ((Object)(object)Instance != (Object)null)
			{
				return Instance.IsOpen();
			}
			return false;
		}
	}
}
