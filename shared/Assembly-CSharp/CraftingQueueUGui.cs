using UnityEngine;
using UnityEngine.UI;

public class CraftingQueueUGui : SingletonComponent<CraftingQueueUGui>
{
	public GameObject queueContainer;

	public GameObject queueItemPrefab;

	private ScrollRect scrollRect;
}
