using System.Collections.Generic;

public static class ChatEmoji
{
	public static void Find(string text, RustEmojiLibrary library, List<EmojiMatch> found, bool richText, bool isServer = false, int messageLength = 0)
	{
		EmojiMatch item = default;
		bool flag = false;
		int num = 0;
		int num2 = 0;
		bool flag2 = false;
		int num3 = 0;
		int length = text.Length;
		if (messageLength > 0)
		{
			num3 = length - messageLength;
		}
		found.Clear();
		for (int i = 0; i < length; i++)
		{
			char c = text[i];
			num2++;
			if (richText)
			{
				if (c == '<')
				{
					bool flag3 = false;
					for (int j = i + 1; j < length && text[j] != '\u200b'; j++)
					{
						if (text[j] == '>')
						{
							flag3 = true;
							break;
						}
						if (text[j] == '<')
						{
							break;
						}
					}
					if (flag3)
					{
						flag2 = true;
						continue;
					}
				}
				if (flag2 && c == '>')
				{
					flag2 = false;
					continue;
				}
				if (flag2)
				{
					continue;
				}
			}
			if (num2 < num3)
			{
				num++;
				continue;
			}
			if (c == ':')
			{
				if (!flag)
				{
					flag = true;
					item.CharIndex = num;
					item.CharIndexWithRichText = num2 - 1;
				}
				else
				{
					if (library.TryGetEmoji(item.Name, out item.Source, out item.SkinVariant, out var _, isServer))
					{
						found.Add(item);
					}
					item = default;
					flag = false;
				}
			}
			else if (flag)
			{
				item.Name += c;
				if (c == ' ')
				{
					item = default;
					flag = false;
				}
			}
			num++;
		}
	}
}
