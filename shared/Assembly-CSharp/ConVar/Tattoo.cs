using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Rust;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace ConVar;

public class Tattoo
{
	[ServerVar(Saved = true)]
	public static float fadePerRad = 0.002f;

	private static readonly List<(BasePlayer bot, Task<(byte[] head, byte[] body)> tattoo)> pendingBotTattoos = new List<(BasePlayer, Task<(byte[], byte[])>)>();

	private static readonly Action ApplyBotTattoosAction = ApplyBotTattoos;

	[ServerVar(Help = "tattoo.setbase <head png path> <body png path> - a missing path leaves that part blank")]
	public static void setbase(ConsoleSystem.Arg arg)
	{
		BasePlayer basePlayer = ArgEx.Player(arg);
		if (!((Object)(object)basePlayer == (Object)null))
		{
			basePlayer.ApplyTattoo(basePlayer, ReadTattooFile(arg.GetString(0)), ReadTattooFile(arg.GetString(1)));
		}
	}

	private static byte[] ReadTattooFile(string path)
	{
		if (!File.Exists(path))
		{
			return Array.Empty<byte>();
		}
		return File.ReadAllBytes(path);
	}

	[ServerVar(Help = "tattoo.edit - opens the tattoo editor on the player you're looking at, or on yourself")]
	public static void edit(ConsoleSystem.Arg arg)
	{
		BasePlayer basePlayer = ArgEx.Player(arg);
		if (!((Object)(object)basePlayer == (Object)null))
		{
			BasePlayer basePlayer2 = RelationshipManager.GetLookingAtPlayer(basePlayer);
			if ((Object)(object)basePlayer2 == (Object)null)
			{
				basePlayer2 = basePlayer;
			}
			if (!basePlayer2.StartTattooSession(basePlayer))
			{
				arg.ReplyWith("That player is already being tattooed");
			}
		}
	}

	[ServerVar(Help = "tattoo.addfade <rads>")]
	public static void addfade(ConsoleSystem.Arg arg)
	{
		ArgEx.Player(arg)?.FadeTattoos(arg.GetFloat(0));
	}

	[ServerVar(Help = "tattoo.randombots - gives every bot its own randomly drawn tattoo, for testing clients that load lots of different ones")]
	public static string randombots(ConsoleSystem.Arg arg)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BasePlayer> enumerator = BasePlayer.bots.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				BasePlayer current = enumerator.Current;
				if (current.IsBot && current.isServer && !current.IsNpc)
				{
					int seed = Random.Range(0, 2147483646);
					pendingBotTattoos.Add((current, Task.Run(() => (DrawRandomTattoo(512, 512, seed), DrawRandomTattoo(2048, 1024, seed + 1)))));
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		if (!Global.Runner.IsInvoking(ApplyBotTattoosAction))
		{
			Global.Runner.InvokeRepeating(ApplyBotTattoosAction, 0f, 0f);
		}
		return $"Drawing tattoos for {pendingBotTattoos.Count} bots";
	}

	private static void ApplyBotTattoos()
	{
		for (int i = 0; i < pendingBotTattoos.Count; i++)
		{
			var (basePlayer, task) = pendingBotTattoos[i];
			if (task.IsCompleted)
			{
				pendingBotTattoos.RemoveAt(i);
				if (basePlayer.IsValid() && !task.IsFaulted)
				{
					basePlayer.ApplyTattoo(basePlayer, task.Result.Item1, task.Result.Item2, null, null, moderate: false);
				}
				break;
			}
		}
		if (pendingBotTattoos.Count == 0)
		{
			Global.Runner.CancelInvoke(ApplyBotTattoosAction);
		}
	}

	private static byte[] DrawRandomTattoo(int width, int height, int seed)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		Random random = new Random(seed);
		Color32[] array = new Color32[width * height];
		for (int i = 0; i < width * height / 40000; i++)
		{
			Color32 val = new Color32((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), byte.MaxValue);
			int num = random.Next(2, 12);
			Vector2 val2 = new Vector2((float)random.Next(width), (float)random.Next(height));
			float num2 = (float)random.NextDouble() * MathF.PI * 2f;
			for (int j = 0; j < 200; j++)
			{
				num2 += ((float)random.NextDouble() - 0.5f) * 0.6f;
				val2 += new Vector2(Mathf.Cos(num2), Mathf.Sin(num2)) * (float)num * 0.5f;
				for (int k = Mathf.Max(0, (int)val2.y - num); k <= Mathf.Min(height - 1, (int)val2.y + num); k++)
				{
					for (int l = Mathf.Max(0, (int)val2.x - num); l <= Mathf.Min(width - 1, (int)val2.x + num); l++)
					{
						Vector2 val3 = new Vector2((float)l, (float)k) - val2;
						if (val3.sqrMagnitude <= (float)(num * num))
						{
							array[k * width + l] = val;
						}
					}
				}
			}
		}
		return ImageConversion.EncodeArrayToPNG((Array)array, (GraphicsFormat)4, (uint)width, (uint)height, 0u);
	}
}
