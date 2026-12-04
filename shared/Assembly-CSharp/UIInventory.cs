public static class UIInventory
{
	public static bool isOpen
	{
		get
		{
			return UIInventoryUGui.isOpen;
		}
		set
		{
			UIInventoryUGui.isOpen = value;
		}
	}

	public static float LastOpened => UIInventoryUGui.LastOpened;
}
