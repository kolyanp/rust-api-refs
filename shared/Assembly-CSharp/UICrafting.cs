public static class UICrafting
{
	public static bool isOpen
	{
		get
		{
			return UICraftingUGui.isOpen;
		}
		set
		{
			UICraftingUGui.isOpen = value;
		}
	}

	public static float LastOpened => UICraftingUGui.LastOpened;
}
