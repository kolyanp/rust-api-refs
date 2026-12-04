using System;
using ConVar;
using Development.Attributes;
using Facepunch.Rust;
using Network;

[ConsoleSystem.Factory("moderation")]
[ResetStaticFields]
public static class UGCModeration
{
	private static UgcUploadQueue uploadQueue = new UgcUploadQueue();

	private static UgcResultPoller resultPoller = new UgcResultPoller();

	private static RealTimeUntil untilNextUpdate;

	[RconVar(Name = "ugc_upload_url")]
	public static string UploadUrl { get; set; } = "https://api.facepunch.com/ugc/rust/upload";

	[RconVar(Name = "ugc_upload_enabled", Saved = true, Help = "Toggle whether player created content (signs, photos, paintings...) are uploaded for moderation")]
	public static bool UploadEnabled { get; set; } = true;

	[ServerVar(Name = "ugc_upload_debounce", Help = "Seconds content waits before it is uploaded for moderation, saving the same content again restarts the wait")]
	public static float UploadDebounce { get; set; } = 120f;

	[ServerVar(Name = "ugc_upload_frequency", Help = "Seconds between checks of the moderation upload queue, at most one upload starts per check")]
	public static float UpdateInterval { get; set; } = 4f;

	[ServerVar(Name = "ugc_upload_retry_cooldown", Help = "Seconds to wait before retrying a failed moderation upload")]
	public static float FailureCooldown { get; set; } = 60f;

	[ServerVar(Name = "ugc_upload_max_attempts", Help = "Number of attempts at uploading content for moderation before giving up")]
	public static int MaxAttempts { get; set; } = 5;

	[ServerVar(Name = "ugc_upload_max_queue", Help = "Maximum content waiting to be uploaded for moderation, the oldest is dropped when full")]
	public static int MaxQueueSize { get; set; } = 1000;

	[RconVar(Name = "ugc_results_url")]
	public static string ResultsUrl { get; set; } = "https://api.facepunch.com/ugc/rust/results";

	[RconVar(Name = "ugc_results_enabled", Saved = true, Help = "Toggle whether moderation results of uploaded player created content are received, content found offensive is flagged so clients can blur it")]
	public static bool ResultsEnabled { get; set; } = true;

	public static bool Enabled
	{
		get
		{
			if (UploadEnabled)
			{
				return Analytics.Manager.ServerFPUploader.Enabled;
			}
			return false;
		}
	}

	public static void Send(BasePlayer player, BaseNetworkable entity, string contentType, uint crc, FileStorage.Type fileType, int frame = 0, bool debounce = true)
	{
		if (Enabled && crc != 0)
		{
			UgcApi.UploadDescription description = new UgcApi.UploadDescription
			{
				Timestamp = DateTime.UtcNow,
				ServerId = ConVar.Server.server_id,
				ServerIp = Net.sv.ip,
				ServerPort = Net.sv.port,
				SteamId = player.UserIDString,
				PlayerName = player.displayName,
				EntityId = entity.net.ID.Value,
				EntityPrefab = entity.ShortPrefabName,
				ContentType = contentType,
				Frame = frame
			};
			uploadQueue.Add(description, crc, fileType, debounce ? UploadDebounce : 0f);
		}
	}

	public static void OnFilesChanged(NetworkableId entityId)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		resultPoller.RefreshFlag(entityId);
	}

	public static bool IsAwaitingModeration(uint crc)
	{
		if (!uploadQueue.Contains(crc))
		{
			return resultPoller.IsAwaitingResult(crc);
		}
		return true;
	}

	public static void Update()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		if (!(RealTimeUntil.op_Implicit(untilNextUpdate) > 0f))
		{
			untilNextUpdate = RealTimeUntil.op_Implicit(UpdateInterval);
			resultPoller.Update();
			uploadQueue.Update(resultPoller);
		}
	}

	public static void Shutdown()
	{
		resultPoller.Close();
	}
}
