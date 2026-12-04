using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Facepunch;
using Facepunch.Rust;
using Newtonsoft.Json;
using UnityEngine;

public static class UgcApi
{
	public class UploadDescription
	{
		public DateTime Timestamp;

		public string ServerId;

		public string ServerIp;

		public int ServerPort;

		public string SteamId;

		public string PlayerName;

		public ulong EntityId;

		public string EntityPrefab;

		public string ContentType;

		public int Frame;
	}

	public struct UploadResponse
	{
		public bool Success;

		public string UploadId;
	}

	public class ModerationResult
	{
		public string Id { get; set; }

		public string Status { get; set; }
	}

	public struct ResultsResponse
	{
		public bool Success;

		public bool Refused;

		public List<ModerationResult> Results;
	}

	private class UploadResponseJson
	{
		public string Id { get; set; }
	}

	private class ResultsRequestJson
	{
		public List<string> Ids { get; set; }
	}

	private class ResultsResponseJson
	{
		public List<ModerationResult> Results { get; set; }
	}

	private static string ApiKey
	{
		get
		{
			if (!string.IsNullOrEmpty(Analytics.AnalyticsSecret))
			{
				return Analytics.AnalyticsSecret;
			}
			return Analytics.AnalyticsPublicKey;
		}
	}

	public static async Task<UploadResponse> Upload(UploadDescription description, byte[] content)
	{
		string uploadUrl = UGCModeration.UploadUrl;
		string text = JsonConvert.SerializeObject((object)description);
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, uploadUrl);
		request.Headers.Add(Analytics.AnalyticsHeader, ApiKey);
		ByteArrayContent byteArrayContent = new ByteArrayContent(content);
		byteArrayContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
		request.Content = new MultipartFormDataContent
		{
			{
				new StringContent(text, Encoding.UTF8, "application/json"),
				"description"
			},
			{ byteArrayContent, "content", "content" }
		};
		if (Analytics.Log || Analytics.DryRun)
		{
			Debug.Log((object)$"UGC POST {uploadUrl}: {content.Length} bytes\n{text}");
		}
		if (Analytics.DryRun)
		{
			return new UploadResponse
			{
				Success = true
			};
		}
		try
		{
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
			using HttpResponseMessage response = await WebUtil.HttpClient.SendAsync(request, timeout.Token);
			if (!response.IsSuccessStatusCode && Analytics.Log)
			{
				Debug.Log((object)$"UGC upload failed: {(int)response.StatusCode} {response.ReasonPhrase}");
			}
			if (!response.IsSuccessStatusCode)
			{
				return new UploadResponse
				{
					Success = false
				};
			}
			return new UploadResponse
			{
				Success = true,
				UploadId = await ReadUploadId(response)
			};
		}
		catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException)
		{
			if (Analytics.Log)
			{
				Debug.Log((object)("HTTP Error when uploading UGC: " + ex.Message));
			}
			return new UploadResponse
			{
				Success = false
			};
		}
	}

	public static async Task<ResultsResponse> RequestResults(List<string> uploadIds)
	{
		using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, UGCModeration.ResultsUrl);
		request.Headers.Add(Analytics.AnalyticsHeader, ApiKey);
		request.Content = new StringContent(JsonConvert.SerializeObject((object)new ResultsRequestJson
		{
			Ids = uploadIds
		}), Encoding.UTF8, "application/json");
		try
		{
			using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10.0));
			using HttpResponseMessage response = await WebUtil.HttpClient.SendAsync(request, timeout.Token);
			if (!response.IsSuccessStatusCode)
			{
				if (Analytics.Log)
				{
					Debug.Log((object)$"UGC results request failed: {(int)response.StatusCode} {response.ReasonPhrase}");
				}
				return new ResultsResponse
				{
					Refused = (response.StatusCode == HttpStatusCode.BadRequest)
				};
			}
			ResultsResponseJson resultsResponseJson = JsonConvert.DeserializeObject<ResultsResponseJson>(await response.Content.ReadAsStringAsync());
			return new ResultsResponse
			{
				Success = true,
				Results = resultsResponseJson?.Results
			};
		}
		catch (Exception ex) when (ex is HttpRequestException || ex is OperationCanceledException || ex is JsonException)
		{
			if (Analytics.Log)
			{
				Debug.Log((object)("HTTP Error when asking for UGC results: " + ex.Message));
			}
			return new ResultsResponse
			{
				Success = false
			};
		}
	}

	private static async Task<string> ReadUploadId(HttpResponseMessage response)
	{
		try
		{
			return JsonConvert.DeserializeObject<UploadResponseJson>(await response.Content.ReadAsStringAsync())?.Id;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}
