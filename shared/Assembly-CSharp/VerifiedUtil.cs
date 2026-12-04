using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using ConVar;
using Facepunch;
using Newtonsoft.Json;
using UnityEngine;

public static class VerifiedUtil
{
	public struct VerifiedCheckResult(bool isVerified, string failReason = null)
	{
		public bool IsVerified = isVerified;

		public bool Exception = false;

		public bool ShowException = true;

		public string FailReason = failReason;
	}

	[JsonModel]
	public class VerifiedStatusResult
	{
		public long RequiredValueUsdCents;

		public long ValueUsdCents;

		[JsonIgnore]
		public bool Exception;

		[JsonIgnore]
		public bool IsVerified
		{
			get
			{
				if (ValueUsdCents >= RequiredValueUsdCents)
				{
					return RequiredValueUsdCents != 0;
				}
				return false;
			}
		}
	}

	[JsonModel]
	private class VerifiedCheckRequest
	{
		public List<ulong> SteamIds { get; set; }
	}

	[JsonModel]
	private class VerifiedCheckResponse
	{
		public Dictionary<ulong, bool> Results { get; set; }
	}

	public const string KickReason = "premium_account_required";

	public static readonly Phrase KickPhrase = new Phrase("premium.kick_phrase", "Your account must be verified to play on this server.");

	public static string VerifiedStatusEndpoint = "https://rust-premium.facepunch.com/api/premium/status";

	private static readonly HttpClient Http = new HttpClient();

	public static async Task<VerifiedCheckResult> CheckIfPlayerIsVerified(ulong steamId)
	{
		try
		{
			List<ulong> players = Pool.Get<List<ulong>>();
			players.Add(steamId);
			Dictionary<ulong, bool> dictionary = await CheckIfPlayersAreVerified(players);
			Pool.FreeUnmanaged<ulong>(ref players);
			if (!dictionary.TryGetValue(steamId, out var value))
			{
				Debug.LogError((object)$"Failed to check if user {steamId} is premium due to user not being in the results");
				return new VerifiedCheckResult(isVerified: false, "Failed to validate premium status: Missing User in Results");
			}
			if (!value)
			{
				return new VerifiedCheckResult(isVerified: false, "premium_account_required");
			}
			return new VerifiedCheckResult(isVerified: true);
		}
		catch (HttpRequestException ex)
		{
			Debug.LogError((object)$"Failed to check if user {steamId} is premium due to a network error");
			Debug.LogException((Exception)ex);
			VerifiedCheckResult result = new VerifiedCheckResult(isVerified: false, "Failed to validate premium status: Network Error");
			result.Exception = true;
			result.ShowException = false;
			return result;
		}
		catch (Exception ex2)
		{
			Debug.LogError((object)$"Failed to check if user {steamId} is premium due to an exception");
			Debug.LogException(ex2);
			VerifiedCheckResult result = new VerifiedCheckResult(isVerified: false, "Failed to validate premium status: Exception");
			result.Exception = true;
			return result;
		}
	}

	public static async Task<Dictionary<ulong, bool>> CheckIfPlayersAreVerified(List<ulong> steamIds)
	{
		if (steamIds == null)
		{
			throw new ArgumentNullException("steamIds");
		}
		if (steamIds.Count == 0)
		{
			throw new ArgumentException("SteamIDs list cannot be empty", "steamIds");
		}
		string content = JsonConvert.SerializeObject((object)new VerifiedCheckRequest
		{
			SteamIds = steamIds
		});
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, Server.verifiedCheckEndpoint);
		request.Content = new StringContent(content, Encoding.UTF8, "application/json");
		using HttpResponseMessage response = await Http.SendAsync(request);
		response.EnsureSuccessStatusCode();
		string text = await response.Content.ReadAsStringAsync();
		VerifiedCheckResponse verifiedCheckResponse = JsonConvert.DeserializeObject<VerifiedCheckResponse>(text);
		if (verifiedCheckResponse?.Results == null || verifiedCheckResponse.Results.Count != steamIds.Count)
		{
			throw new Exception("Premium verify endpoint returned malformed response: " + text);
		}
		return verifiedCheckResponse.Results;
	}

	static VerifiedUtil()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
	}
}
