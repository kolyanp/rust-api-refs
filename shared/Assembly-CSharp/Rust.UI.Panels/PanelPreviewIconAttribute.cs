using System;

namespace Rust.UI.Panels;

[AttributeUsage(AttributeTargets.Class)]
public sealed class PanelPreviewIconAttribute : Attribute
{
	public string Property { get; }

	public PanelPreviewIconAttribute(string property)
	{
		Property = property;
	}
}
