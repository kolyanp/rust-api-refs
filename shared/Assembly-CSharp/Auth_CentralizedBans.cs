using System;
using System.Collections;
using ConVar;
using Facepunch.Extend;
using Facepunch.Math;
using Network;
using Newtonsoft.Json.Linq;
using Oxide.Core;
using ProtoBuf;
using UnityEngine;
using UnityEngine.Networking;

public static class Auth_CentralizedBans
{
	[JsonModel]
	private class BanPayload
	{
		public ulong steamId;

		public string reason;

		public long expiryDate;

		public bool isMute;
	}

	private static readonly BanPayload payloadData = new BanPayload();

	public static IEnumerator Run(Connection connection)
	{
		int num = default;
		UnityWebRequest ownerRequest = default;
		UnityWebRequest userRequest = default;
		while (Interface.CallHook("OnCentralizedBanCheck", connection) == null)
		{
			string text2;
			switch (num)
			{
			default:
				yield break;
			case 0:
				connection.authStatusCentralizedBans = string.Empty;
				if (!connection.active || connection.rejected)
				{
					yield break;
				}
				if (string.IsNullOrWhiteSpace(ConVar.Server.bansServerEndpoint) || !ConVar.Server.bansServerEndpoint.StartsWith("http"))
				{
					connection.authStatusCentralizedBans = "ok";
					yield break;
				}
				if (!ConVar.Server.bansServerEndpoint.EndsWith("/") && !ConVar.Server.bansServerEndpoint.EndsWith("="))
				{
					ConVar.Server.bansServerEndpoint += "/";
				}
				if (connection.ownerid != 0L && connection.ownerid != connection.userid)
				{
					string text = ConVar.Server.bansServerEndpoint + connection.ownerid;
					ownerRequest = UnityWebRequest.Get(text);
					ownerRequest.timeout = ConVar.Server.bansServerTimeout;
					yield return ownerRequest.SendWebRequest();
					break;
				}
				goto IL_0186;
			case 1:
			{
				if (CheckIfPlayerBanned(connection.ownerid, connection, ownerRequest, out var _))
				{
					connection.authStatusCentralizedBans = "banned_account_owner";
					yield break;
				}
				ownerRequest = null;
				goto IL_0186;
			}
			case 2:
				{
					if (CheckIfPlayerBanned(connection.userid, connection, userRequest, out var isPremium))
					{
						connection.authStatusCentralizedBans = "banned_account_player";
						yield break;
					}
					if (isPremium)
					{
						connection.skipQueue = true;
					}
					connection.authStatusCentralizedBans = "ok";
					yield break;
				}
				IL_0186:
				text2 = ConVar.Server.bansServerEndpoint + connection.userid;
				userRequest = UnityWebRequest.Get(text2);
				userRequest.timeout = ConVar.Server.bansServerTimeout;
				yield return userRequest.SendWebRequest();
				break;
			}
		}
	}

	private static bool CheckIfPlayerBanned(ulong steamId, Connection connection, UnityWebRequest request, out bool isPremium)
	{
		isPremium = false;
		if (request.isNetworkError)
		{
			Debug.LogError((object)("Failed to check centralized bans due to a network error (" + request.error + ")"));
			if (ConVar.Server.bansServerFailureMode == 1)
			{
				Reject("Centralized Ban Error: Network Error");
				return true;
			}
			return false;
		}
		if (request.responseCode == 404)
		{
			ClearMute(steamId);
			return false;
		}
		if (request.isHttpError)
		{
			Debug.LogError((object)$"Failed to check centralized bans due to a server error ({request.responseCode}: {request.error})");
			if (ConVar.Server.bansServerFailureMode == 1)
			{
				Reject("Centralized Ban Error: Server Error");
				return true;
			}
			return false;
		}
		try
		{
			payloadData.steamId = 0uL;
			payloadData.reason = null;
			payloadData.expiryDate = 0L;
			payloadData.isMute = false;
			JObject val = JObject.Parse(request.downloadHandler.text);
			JObject val2 = val;
			if (val.ContainsKey("isPremium"))
			{
				isPremium = ((JToken)val).Value<bool>((object)"isPremium");
				JToken val3 = val["ban"];
				val2 = (JObject)(object)((val3 is JObject) ? val3 : null);
				if (val2 == null)
				{
					ClearMute(steamId);
					return false;
				}
			}
			JsonUtility.FromJsonOverwrite(((object)val2).ToString(), (object)payloadData);
			if (payloadData.expiryDate > 0 && Epoch.Current >= payloadData.expiryDate)
			{
				return false;
			}
			if (payloadData.steamId != steamId)
			{
				Debug.LogError((object)$"Failed to check centralized bans due to SteamID mismatch (expected {steamId}, got {payloadData.steamId})");
				if (ConVar.Server.bansServerFailureMode == 1)
				{
					Reject("Centralized Ban Error: SteamID Mismatch");
					return true;
				}
				return false;
			}
			string text = payloadData.reason ?? "no reason given";
			string text2 = ((payloadData.expiryDate > 0) ? (" for " + NumberExtensions.FormatSecondsLong(payloadData.expiryDate - Epoch.Current)) : "");
			if (payloadData.isMute)
			{
				PlayerState val4 = SingletonComponent<ServerMgr>.Instance.playerStateManager.Get(steamId);
				val4.chatMuted = true;
				if (payloadData.expiryDate > 0)
				{
					val4.chatMuteExpiryTimestamp = payloadData.expiryDate;
				}
				else
				{
					val4.chatMuteExpiryTimestamp = 0.0;
				}
				return false;
			}
			Reject("You are banned from this server" + text2 + " (" + text + ")");
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError((object)("Failed to check centralized bans due to a malformed response: " + request.downloadHandler.text));
			Debug.LogException(ex);
			if (ConVar.Server.bansServerFailureMode == 1)
			{
				Reject("Centralized Ban Error: Malformed Response");
				return true;
			}
			return false;
		}
		void Reject(string reason)
		{
			ConnectionAuth.Reject(connection, reason);
			PlatformService.Instance.EndPlayerSession(connection.userid);
		}
	}

	private static void ClearMute(ulong steamId)
	{
		PlayerState val = SingletonComponent<ServerMgr>.Instance.playerStateManager.Get(steamId);
		if (val.chatMuted || val.chatMuteExpiryTimestamp != 0.0)
		{
			val.chatMuted = false;
			val.chatMuteExpiryTimestamp = 0.0;
		}
	}
}
