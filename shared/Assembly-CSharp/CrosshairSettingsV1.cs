public struct CrosshairSettingsV1
{
	public bool DynamicVisibility;

	public bool DynamicSpacing;

	public int Style;

	public int Color;

	public float DotSize;

	public float Spacing;

	public float Length;

	public float Width;

	public bool Outline;

	public int OutlineColor;

	public static CrosshairSettingsV1 Default => new CrosshairSettingsV1
	{
		DynamicVisibility = true,
		DynamicSpacing = true,
		Style = 0,
		Color = 0,
		DotSize = 1.7f,
		Spacing = 1f,
		Length = 7f,
		Width = 2f,
		Outline = false,
		OutlineColor = 0
	};
}
