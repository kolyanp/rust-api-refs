public static class UI_LoadingScreen
{
	public static bool isOpen => UI_LoadingScreenUGui.isOpen;

	public static void Update(string subtitle)
	{
		UI_LoadingScreenUGui.Update(subtitle);
	}

	public static void Update(string title, string subtitle)
	{
		UI_LoadingScreenUGui.Update(title, subtitle);
	}
}
