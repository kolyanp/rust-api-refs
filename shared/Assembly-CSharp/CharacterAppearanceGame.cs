using System;
using System.Collections.Generic;
using System.IO;
using Facepunch;
using ProtoBuf;
using Rust;
using SilentOrbit.ProtocolBuffers;
using UnityEngine;

public static class CharacterAppearanceGame
{
	public static bool LockForWipe(PlayerState state, string wipeId, in CharacterAppearance appearance)
	{
		if (string.IsNullOrEmpty(wipeId) || state.characterWipeId == wipeId)
		{
			return false;
		}
		PlayerAppearance characterAppearance = state.characterAppearance;
		if (characterAppearance != null)
		{
			characterAppearance.ResetToPool();
		}
		state.characterAppearance = ToProto(in appearance);
		state.characterWipeId = wipeId;
		return true;
	}

	public static CharacterAppearance ReadFile(string path)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		byte[] array = File.ReadAllBytes(path);
		if (array.Length == 0)
		{
			return CharacterAppearance.Empty;
		}
		PlayerAppearance val = PlayerAppearance.Deserialize(array);
		try
		{
			return FromProto(val);
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public static void WriteFile(string path, in CharacterAppearance appearance)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		PlayerAppearance val = ToProto(in appearance);
		try
		{
			using FileStream fileStream = File.Create(path);
			if (val != null)
			{
				ProtoStreamExtensions.WriteToStream((IProto)(object)val, (Stream)fileStream, false, 2097152);
			}
		}
		finally
		{
			((IDisposable)val)?.Dispose();
		}
	}

	public static PlayerAppearance ToProto(in CharacterAppearance appearance)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		CharacterAppearance val = appearance;
		if (val.IsEmpty)
		{
			return null;
		}
		PlayerAppearance val2 = Pool.Get<PlayerAppearance>();
		val = appearance;
		val2.packed = val.Pack();
		val = appearance;
		val2.packedExtra = val.PackExtra();
		val = appearance;
		if (val.HasCosmetics)
		{
			val2.cosmetics = Pool.Get<List<uint>>();
			val2.cosmetics.AddRange(appearance.cosmetics);
		}
		return val2;
	}

	public static CharacterAppearance FromProto(PlayerAppearance msg)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		if (msg != null)
		{
			return CharacterAppearance.Unpack(msg.packed, msg.packedExtra, msg.cosmetics);
		}
		return CharacterAppearance.Empty;
	}

	public static bool ResolveIsFemale(ulong steamid, in CharacterAppearance appearance)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		CharacterAppearance val = appearance;
		if (!val.IsEmpty && appearance.gender >= 0)
		{
			return appearance.gender == 1;
		}
		return DeriveIsFemale(steamid);
	}

	public static bool DeriveIsFemale(ulong steamid)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		State state = Random.state;
		Random.InitState((int)(4332 + steamid));
		float num = Random.Range(0f, 1f);
		Random.state = state;
		return num > 0.5f;
	}
}
