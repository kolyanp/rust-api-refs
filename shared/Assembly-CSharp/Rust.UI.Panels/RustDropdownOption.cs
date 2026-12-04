using System;

namespace Rust.UI.Panels;

[Serializable]
public sealed class RustDropdownOption
{
	public string value;

	public Phrase label;

	public string untranslated;

	public string colour;

	public Phrase Text
	{
		get
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Expected Obj, but got Unknown
			if (!string.IsNullOrEmpty(untranslated))
			{
				return new Phrase("", untranslated);
			}
			return label;
		}
	}
}
