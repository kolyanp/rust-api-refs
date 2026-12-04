using UnityEngine;

public class UISleepingScreen : SingletonComponent<UISleepingScreen>, IUIScreen
{
	protected Canvas canvas;

	protected CanvasGroup canvasGroup;

	private bool visible;

	private void AwakeUGui()
	{
		canvasGroup = ((Component)this).GetComponent<CanvasGroup>();
		canvas = ((Component)this).GetComponent<Canvas>();
	}

	private void SetVisibleUGui(bool b)
	{
		if ((Object)(object)canvas != (Object)null)
		{
			((Behaviour)canvas).enabled = b;
		}
		canvasGroup.alpha = (visible ? 1f : 0f);
	}

	protected override void Awake()
	{
		base.Awake();
		AwakeUGui();
		visible = true;
	}

	public void SetVisible(bool b)
	{
		if (visible != b)
		{
			visible = b;
			SetVisibleUGui(b);
		}
	}
}
