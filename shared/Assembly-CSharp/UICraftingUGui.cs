using UnityEngine;

public class UICraftingUGui : SingletonComponent<UICraftingUGui>
{
	public GameObject skinViewerPrefab;

	public GamepadCraftingHints GamepadHints;

	public static bool isOpen;

	public static float LastOpened;
}
