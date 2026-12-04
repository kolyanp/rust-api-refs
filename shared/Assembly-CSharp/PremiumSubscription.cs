using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Development.Attributes;
using Facepunch;
using Rust;
using UnityEngine;

[ResetStaticFields]
public static class PremiumSubscription
{
	private struct Subscription
	{
		public bool IsSubscribed;

		public RealTimeSince LastChecked;
	}

	public const int MarkerItemId = 200001;

	private const float StaleSeconds = 300f;

	private const int SleepersPerRequest = 100;

	private static Dictionary<ulong, Subscription> subscriptions = new Dictionary<ulong, Subscription>();

	public static bool IsSubscribed(ulong steamId)
	{
		if (subscriptions.TryGetValue(steamId, out var value))
		{
			return value.IsSubscribed;
		}
		return false;
	}

	public static Task RefreshIfStale(ulong steamId)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		if (!subscriptions.TryGetValue(steamId, out var value) || !(RealTimeSince.op_Implicit(value.LastChecked) < 300f))
		{
			return Refresh(steamId);
		}
		return Task.CompletedTask;
	}

	public static Task Refresh(ulong steamId)
	{
		return Refresh(new ulong[1] { steamId });
	}

	public static async Task Refresh(ulong[] steamIds)
	{
		try
		{
			HashSet<ulong> hashSet = await CheckSubscriptions(steamIds);
			foreach (ulong num in steamIds)
			{
				bool flag = hashSet.Contains(num);
				bool flag2 = flag != IsSubscribed(num);
				subscriptions[num] = new Subscription
				{
					IsSubscribed = flag,
					LastChecked = RealTimeSince.op_Implicit(0f)
				};
				if (flag2 && BasePlayer.TryFindAwakeOrSleepingByID(num, out var basePlayer))
				{
					basePlayer.OnPremiumSubscriptionChanged();
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning((object)("Couldn't check the premium subscription of " + string.Join(", ", steamIds) + ": " + ex.Message));
		}
	}

	public static void RefreshConnectedPlayers()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<BasePlayer> enumerator = BasePlayer.activePlayerList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Refresh(enumerator.Current.userID);
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
	}

	public static void RefreshSleepingPlayers()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		List<ulong> list = new List<ulong>();
		Enumerator<BasePlayer> enumerator = BasePlayer.sleepingPlayerList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				BasePlayer current = enumerator.Current;
				CharacterAppearance requestedAppearance = current.RequestedAppearance;
				if (!requestedAppearance.IsEmpty)
				{
					list.Add(current.userID);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		for (int i = 0; i < list.Count; i += 100)
		{
			Refresh(list.GetRange(i, Math.Min(100, list.Count - i)).ToArray());
		}
	}

	private static Task<HashSet<ulong>> CheckSubscriptions(ulong[] steamIds)
	{
		return PremiumPass.HasPerks(steamIds);
	}
}
