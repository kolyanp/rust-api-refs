using Rust.UI;
using Rust.UI.MainMenu;
using UnityEngine;
using UnityEngine.UI;

public class TechTreeDialogUGui : TechTreeDialog, IInventoryChanged
{
	private const string techTreeLevelPrefKey = "techTreeLevel";

	private TechTreeData[] dataOptions;

	public RustButton[] tierButtons;

	public UI_SettingsTabButton[] tierSearchResults;

	public GameObjectRef entryPrefab;

	public GameObjectRef groupPrefab;

	public GameObjectRef linePrefab;

	public RectTransform contents;

	public TechTreeSelectedNodeUI selectedNodeUI;

	public GameObjectRef unlockEffect;

	public GameObjectRef multiUnlockEffect;

	public GameObjectRef prototypeFailEffect;

	public RustText researchItemCount;

	public RawImage[] researchItemIcons;

	private Vector2 startPos = Vector2.zero;

	public ScrollRectZoom zoom;

	public TechTreeData data
	{
		get
		{
			if (dataOptions == null)
			{
				return null;
			}
			return dataOptions[selectedDataIndex];
		}
	}

	private int selectedDataIndex
	{
		get
		{
			return PlayerPrefs.GetInt("techTreeLevel", 0);
		}
		set
		{
			PlayerPrefs.SetInt("techTreeLevel", value);
		}
	}

	public TechTreeDialogUGui()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
	}
}
