using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class UgcUploadQueue
{
	private class PendingUpload
	{
		public UgcApi.UploadDescription Description;

		public uint Crc;

		public FileStorage.Type FileType;

		public RealTimeUntil UntilUpload;

		public int FailedAttempts;

		public Task<UgcApi.UploadResponse> UploadTask;

		public bool IsSameContent(PendingUpload other)
		{
			if (Description.EntityId == other.Description.EntityId)
			{
				return Description.Frame == other.Description.Frame;
			}
			return false;
		}
	}

	private readonly List<PendingUpload> pendingUploads = new List<PendingUpload>();

	private PendingUpload currentUpload;

	public void Add(UgcApi.UploadDescription description, uint crc, FileStorage.Type fileType, float uploadDelay)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		PendingUpload newUpload = new PendingUpload
		{
			Description = description,
			Crc = crc,
			FileType = fileType,
			UntilUpload = RealTimeUntil.op_Implicit(uploadDelay)
		};
		pendingUploads.RemoveAll((PendingUpload upload) => upload.IsSameContent(newUpload));
		pendingUploads.Add(newUpload);
		int num = Mathf.Max(UGCModeration.MaxQueueSize, 0);
		if (pendingUploads.Count > num)
		{
			pendingUploads.RemoveRange(0, pendingUploads.Count - num);
		}
	}

	public bool Contains(uint crc)
	{
		return pendingUploads.Exists((PendingUpload upload) => upload.Crc == crc);
	}

	public void Update(UgcResultPoller resultPoller)
	{
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		if (currentUpload != null)
		{
			if (!currentUpload.UploadTask.IsCompleted)
			{
				return;
			}
			FinishUpload(resultPoller);
		}
		if (pendingUploads.Count == 0)
		{
			return;
		}
		if (!UGCModeration.Enabled)
		{
			pendingUploads.Clear();
			return;
		}
		for (int i = 0; i < pendingUploads.Count; i++)
		{
			PendingUpload upload = pendingUploads[i];
			if (RealTimeUntil.op_Implicit(upload.UntilUpload) > 0f)
			{
				continue;
			}
			try
			{
				byte[] content = FileStorage.server.GetByCrc(upload.Crc, upload.FileType);
				if (content == null)
				{
					pendingUploads.RemoveAt(i);
					i--;
					continue;
				}
				upload.UploadTask = Task.Run(() => UgcApi.Upload(upload.Description, content));
				currentUpload = upload;
				break;
			}
			catch (Exception ex)
			{
				Debug.LogException(ex);
				pendingUploads.RemoveAt(i);
				i--;
			}
		}
	}

	private void FinishUpload(UgcResultPoller resultPoller)
	{
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		Task<UgcApi.UploadResponse> uploadTask = currentUpload.UploadTask;
		if (uploadTask.IsCompletedSuccessfully && uploadTask.Result.Success)
		{
			pendingUploads.Remove(currentUpload);
			resultPoller.AwaitResult(uploadTask.Result.UploadId, currentUpload.Crc);
		}
		else
		{
			if (uploadTask.IsFaulted)
			{
				Debug.LogException((Exception)uploadTask.Exception);
			}
			currentUpload.FailedAttempts++;
			if (currentUpload.FailedAttempts >= UGCModeration.MaxAttempts)
			{
				Debug.LogWarning((object)$"Gave up uploading {currentUpload.Description.ContentType} for moderation after {UGCModeration.MaxAttempts} attempts");
				pendingUploads.Remove(currentUpload);
			}
			else
			{
				currentUpload.UntilUpload = RealTimeUntil.op_Implicit(UGCModeration.FailureCooldown);
			}
		}
		currentUpload.UploadTask = null;
		currentUpload = null;
	}
}
