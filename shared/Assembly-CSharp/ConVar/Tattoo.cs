using System;
using System.IO;
using UnityEngine;

namespace ConVar;

public class Tattoo
{
	[ServerVar(Saved = true)]
	public static float fadePerRad = 0.002f;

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
}
