using System.Collections.Generic;
using Facepunch;

public class UgcFlaggedContent
{
	private readonly UgcUploadDatabase database;

	private readonly HashSet<uint> flaggedCrcs = new HashSet<uint>();

	public UgcFlaggedContent(UgcUploadDatabase database)
	{
		this.database = database;
		foreach (uint item in database.ReadFlagged())
		{
			flaggedCrcs.Add(item);
		}
	}

	public void SetFlagged(uint crc, bool isFlagged)
	{
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		if (isFlagged && flaggedCrcs.Add(crc))
		{
			database.AddFlagged(crc);
		}
		else if (!isFlagged && flaggedCrcs.Remove(crc))
		{
			database.RemoveFlagged(crc);
		}
		List<NetworkableId> list = Pool.Get<List<NetworkableId>>();
		FileStorage.server.GetEntitiesByCrc(crc, list);
		foreach (NetworkableId item in list)
		{
			UpdateBadContentFlag(item, filesChanged: false);
		}
		Pool.FreeUnmanaged<NetworkableId>(ref list);
	}

	public void Refresh(NetworkableId entityId)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		UpdateBadContentFlag(entityId, filesChanged: true);
	}

	private void UpdateBadContentFlag(NetworkableId entityId, bool filesChanged)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		if (!(BaseNetworkable.serverEntities.Find(entityId) is BaseEntity baseEntity) || !(baseEntity is ICensorableContent censorableContent) || baseEntity.IsDestroyed)
		{
			return;
		}
		Dictionary<ulong, uint> dictionary = Pool.Get<Dictionary<ulong, uint>>();
		FileStorage.server.GetCrcs(baseEntity.net.ID, dictionary);
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		foreach (var (part, num3) in dictionary)
		{
			if (censorableContent.IsCensorableFile(part))
			{
				flag = true;
				if (flaggedCrcs.Contains(num3))
				{
					flag2 = true;
					break;
				}
				if (!filesChanged && UGCModeration.IsAwaitingModeration(num3))
				{
					flag3 = true;
				}
			}
		}
		Pool.FreeUnmanaged<ulong, uint>(ref dictionary);
		bool flag4 = baseEntity.HasFlag(BaseEntity.Flags.Reserved15) && (filesChanged ? flag : flag3);
		bool flag5 = flag2 | flag4;
		if (baseEntity.HasFlag(BaseEntity.Flags.Reserved15) == flag5)
		{
			return;
		}
		using BaseEntity.FlagsUpdateScope flagsUpdateScope = baseEntity.StartSetFlags(BaseEntity.FlagsUpdateMode.SendNetworkUpdate_Flags);
		flagsUpdateScope.Set(BaseEntity.Flags.Reserved15, flag5);
	}
}
