using System;
using System.Text.RegularExpressions;
using UnityEngine;

public static class MapHelper
{
	public static Nullable StringToGrid(string text)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		Match match = new Regex("^([a-zA-Z]+)(\\d+)$").Match(text);
		if (!match.Success)
		{
			return null;
		}
		int num = 0;
		string text2 = match.Groups[1].Value.ToLower();
		foreach (char c in text2)
		{
			num = num * 26 + c - 97 + 1;
		}
		num--;
		if (!int.TryParse(match.Groups[2].Value, out var result))
		{
			return null;
		}
		return new Vector2i(num, result);
	}

	public static int GridCellsAcross()
	{
		float num = 146.28572f;
		return Mathf.FloorToInt((float)World.Size / num + 0.001f);
	}

	public static Vector3 GridToPosition(Vector2i grid)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		int num = GridCellsAcross();
		float num2 = World.Size / num;
		Vector2 val = new Vector2((float)(0L - (long)World.Size) / 2f, (float)World.Size / 2f);
		Vector2 val2 = new Vector2((float)grid.x * num2, (float)grid.y * num2);
		return new Vector3(val.x + val2.x, 0f, val.y - val2.y) + new Vector3(num2 / 2f, 0f, num2 / -2f);
	}

	public static Nullable StringToPosition(string text)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		Nullable val = StringToGrid(text);
		if (!val.HasValue)
		{
			return null;
		}
		return GridToPosition(val.Value);
	}

	public static string PositionToString(Vector3 position)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		return GridToString(PositionToGrid(position));
	}

	public static Vector2i PositionToGrid(Vector3 position)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		int num = GridCellsAcross();
		float num2 = World.Size / num;
		Vector2 val = new Vector2((float)(0L - (long)World.Size) / 2f, (float)World.Size / 2f);
		Vector2 val2 = new Vector2(position.x - val.x, val.y - position.z);
		int num3 = Mathf.FloorToInt(val2.x / num2);
		int num4 = Mathf.FloorToInt(val2.y / num2);
		return new Vector2i(num3, num4);
	}

	public static string GridToString(Vector2i grid)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		grid.x = Mathf.Max(grid.x, 0);
		int num = grid.x + 1;
		string text = "";
		while (num > 0)
		{
			num--;
			text = (char)(65 + num % 26) + text;
			num /= 26;
		}
		return $"{text}{grid.y}";
	}
}
