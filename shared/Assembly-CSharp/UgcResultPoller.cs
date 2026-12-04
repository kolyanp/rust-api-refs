using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Facepunch;
using Facepunch.Rust;
using UnityEngine;

public class UgcResultPoller
{
	private class UploadAwaitingResult
	{
		public uint Crc;

		public long UploadedAt;

		public bool Polled;
	}

	private UgcUploadDatabase database;

	private bool databaseFailedToOpen;

	private UgcFlaggedContent flaggedContent;

	private readonly Dictionary<string, UploadAwaitingResult> uploadsAwaitingResult = new Dictionary<string, UploadAwaitingResult>();

	private Task<UgcApi.ResultsResponse> pollRequest;

	private List<string> polledUploadIds;

	private RealTimeUntil untilNextPoll;

	private float pollDelay = 5f;

	public void AwaitResult(string uploadId, uint crc)
	{
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(uploadId) || !UGCModeration.ResultsEnabled || !OpenDatabase())
		{
			return;
		}
		if (uploadsAwaitingResult.Count >= 1000)
		{
			if (Analytics.Log)
			{
				Debug.Log((object)$"Already waiting on {uploadsAwaitingResult.Count} UGC moderation results, not waiting on {uploadId}");
			}
			return;
		}
		long uploadedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		uploadsAwaitingResult[uploadId] = new UploadAwaitingResult
		{
			Crc = crc,
			UploadedAt = uploadedAt
		};
		database.AddAwaitingResult(uploadId, crc, uploadedAt);
		untilNextPoll = RealTimeUntil.op_Implicit(Mathf.Max(RealTimeUntil.op_Implicit(untilNextPoll), 5f));
	}

	public void RefreshFlag(NetworkableId entityId)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		flaggedContent?.Refresh(entityId);
	}

	public bool IsAwaitingResult(uint crc)
	{
		foreach (UploadAwaitingResult value in uploadsAwaitingResult.Values)
		{
			if (value.Crc == crc)
			{
				return true;
			}
		}
		return false;
	}

	public void Update()
	{
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		if (!UGCModeration.ResultsEnabled || !UGCModeration.Enabled || !OpenDatabase())
		{
			pollRequest = null;
			return;
		}
		if (pollRequest != null)
		{
			if (!pollRequest.IsCompleted)
			{
				return;
			}
			FinishPoll();
		}
		GiveUpOnOldUploads();
		if (uploadsAwaitingResult.Count == 0)
		{
			pollDelay = 5f;
		}
		else if (RealTimeUntil.op_Implicit(untilNextPoll) <= 0f)
		{
			StartPoll();
		}
	}

	public void Close()
	{
		pollRequest = null;
		polledUploadIds = null;
		database?.Close();
		database = null;
		flaggedContent = null;
		uploadsAwaitingResult.Clear();
	}

	private bool OpenDatabase()
	{
		if (database != null)
		{
			return true;
		}
		if (databaseFailedToOpen)
		{
			return false;
		}
		UgcUploadDatabase ugcUploadDatabase = new UgcUploadDatabase();
		try
		{
			ugcUploadDatabase.Open();
			foreach (var (key, crc, uploadedAt) in ugcUploadDatabase.ReadAwaitingResult())
			{
				uploadsAwaitingResult[key] = new UploadAwaitingResult
				{
					Crc = crc,
					UploadedAt = uploadedAt
				};
			}
			flaggedContent = new UgcFlaggedContent(ugcUploadDatabase);
			database = ugcUploadDatabase;
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogException(ex);
			Debug.LogWarning((object)"UGC moderation results are off until the server restarts, the database of awaited results couldn't be opened");
			ugcUploadDatabase.Close();
			databaseFailedToOpen = true;
			return false;
		}
	}

	private void StartPoll()
	{
		List<string> uploadIds = new List<string>(uploadsAwaitingResult.Keys);
		polledUploadIds = uploadIds;
		pollRequest = Task.Run(() => UgcApi.RequestResults(uploadIds));
	}

	private void FinishPoll()
	{
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		Task<UgcApi.ResultsResponse> task = pollRequest;
		pollRequest = null;
		if (task.IsFaulted)
		{
			Debug.LogException((Exception)task.Exception);
		}
		UgcApi.ResultsResponse resultsResponse = (task.IsCompletedSuccessfully ? task.Result : default(UgcApi.ResultsResponse));
		if (resultsResponse.Refused)
		{
			Debug.LogWarning((object)$"UGC moderation backend refused the request for results, no longer waiting on {uploadsAwaitingResult.Count} results");
			uploadsAwaitingResult.Clear();
			database.RemoveAllAwaitingResult();
			return;
		}
		int num = 0;
		if (resultsResponse.Success)
		{
			foreach (string polledUploadId in polledUploadIds)
			{
				if (uploadsAwaitingResult.TryGetValue(polledUploadId, out var value))
				{
					value.Polled = true;
				}
			}
			if (resultsResponse.Results != null)
			{
				foreach (UgcApi.ModerationResult result in resultsResponse.Results)
				{
					if (ApplyResult(result))
					{
						num++;
					}
				}
			}
		}
		pollDelay = ((num > 0) ? 5f : Mathf.Min(pollDelay * 2f, 60f));
		untilNextPoll = RealTimeUntil.op_Implicit(pollDelay);
	}

	private bool ApplyResult(UgcApi.ModerationResult result)
	{
		if (result == null || result.Id == null || !uploadsAwaitingResult.Remove(result.Id, out var value))
		{
			return false;
		}
		database.RemoveAwaitingResult(result.Id);
		if (Analytics.Log)
		{
			Debug.Log((object)("UGC moderation result for " + result.Id + ": " + result.Status));
		}
		if (result.Status == "Flagged")
		{
			flaggedContent.SetFlagged(value.Crc, isFlagged: true);
		}
		else if (result.Status == "Clean")
		{
			flaggedContent.SetFlagged(value.Crc, isFlagged: false);
		}
		return true;
	}

	private void GiveUpOnOldUploads()
	{
		long num = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
		List<string> list = null;
		foreach (KeyValuePair<string, UploadAwaitingResult> item in uploadsAwaitingResult)
		{
			if (item.Value.Polled && num - item.Value.UploadedAt > 900)
			{
				if (list == null)
				{
					list = Pool.Get<List<string>>();
				}
				list.Add(item.Key);
			}
		}
		if (list == null)
		{
			return;
		}
		foreach (string item2 in list)
		{
			uploadsAwaitingResult.Remove(item2);
			database.RemoveAwaitingResult(item2);
		}
		if (Analytics.Log)
		{
			Debug.Log((object)$"Gave up waiting on {list.Count} UGC moderation results");
		}
		Pool.FreeUnmanaged<string>(ref list);
	}
}
