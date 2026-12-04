using UnityEngine;
using UnityEngine.UI;

namespace Facepunch;

public class PerformanceUI : MonoBehaviour
{
	public GameObject timingGroup;

	public VerticalLayoutGroup groupLayout;

	public LayoutElement[] rainbow;

	public GameObject buildInfoGroup;

	public GameObject netInfoGroup;

	public Text buildDate;

	public Text clientVersion;

	public Text serverVersion;

	public Text fps;

	public Text ms;

	public Text mb;

	public Text gc;

	public Slider mainThreadBar;

	public Slider renderThreadBar;

	public RectTransform renderThreadThreshold;

	public Slider gpuBar;

	public LayoutElement mainThreadWorkFill;

	public LayoutElement mainThreadWaitFill;

	public Text mainThreadTime;

	public Text renderThreadTime;

	public Text gpuTime;

	private Canvas Canvas;

	private float updateTime;
}
