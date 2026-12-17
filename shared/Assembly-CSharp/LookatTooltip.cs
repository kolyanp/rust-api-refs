public static class LookatTooltip
{
	public static bool Enabled = true;

	[ClientVar(Saved = true, Help = "Changes the interaction crosshair visuals (0 = default, 1 = no texts, 2 = no texts and no icon)")]
	public static int crosshairMode = 0;
}
