public static class StreamerModeText
{
	public static string Sanitize(string text, BasePlayer ply = null)
	{
		if (!BasePlayer.HasStreamerMode(ply))
		{
			return text;
		}
		return "STREAMER MODE ENABLED";
	}

	public static string SanitizeCustomMessage(string text, string message, BasePlayer ply = null)
	{
		if (!BasePlayer.HasStreamerMode(ply))
		{
			return text;
		}
		return message;
	}

	public static string SanitizeShort(string text, BasePlayer ply = null)
	{
		if (!BasePlayer.HasStreamerMode(ply))
		{
			return text;
		}
		return "?";
	}
}
