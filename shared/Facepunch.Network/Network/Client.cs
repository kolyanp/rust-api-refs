using System;
using Facepunch;
using Network.Visibility;
using ProtoBuf;
using UnityEngine;

namespace Network;

public class Client : BaseNetwork
{
	public static int MaxReceiveTime = 10;

	public static int MaxReadQueueLength = 500;

	public static int MaxWriteQueueLength = 500;

	public static int MaxDecryptQueueLength = 500;

	public static int MaxReadQueueBytes = 52428800;

	public static int MaxWriteQueueBytes = 52428800;

	public static int MaxDecryptQueueBytes = 52428800;

	public static int MaxMainThreadWait = 100;

	public static int MaxReadThreadWait = 100;

	public static int MaxWriteThreadWait = 100;

	public static int MaxDecryptThreadWait = 100;

	public Manager visibility;

	public static string disconnectReason;

	public Stats IncomingStats = new Stats();

	public IClientCallback callbackHandler;

	protected override int MaxReceiveTimeValue => MaxReceiveTime;

	protected override int MaxReadQueueLengthValue => MaxReadQueueLength;

	protected override int MaxWriteQueueLengthValue => MaxWriteQueueLength;

	protected override int MaxDecryptQueueLengthValue => MaxDecryptQueueLength;

	protected override int MaxReadQueueBytesValue => MaxReadQueueBytes;

	protected override int MaxWriteQueueBytesValue => MaxWriteQueueBytes;

	protected override int MaxDecryptQueueBytesValue => MaxDecryptQueueBytes;

	protected override int MaxMainThreadWaitValue => MaxMainThreadWait;

	protected override int MaxReadThreadWaitValue => MaxReadThreadWait;

	protected override int MaxWriteThreadWaitValue => MaxWriteThreadWait;

	protected override int MaxDecryptThreadWaitValue => MaxDecryptThreadWait;

	public Connection Connection { get; protected set; }

	public virtual bool IsPlaying { get; }

	public virtual int MaxMessageSize => 4194304;

	public string ConnectedAddress { get; set; } = "unset";

	public int ConnectedPort { get; set; }

	public string ServerName { get; set; }

	public bool IsOfficialServer { get; set; }

	public bool IsRecording
	{
		get
		{
			if (Connection == null)
			{
				return false;
			}
			return Connection.IsRecording;
		}
	}

	public string RecordFilename => Connection.RecordFilename;

	public TimeSpan RecordTimeElapsed => Connection.RecordTimeElapsed;

	public virtual bool Connect(string strURL, int port)
	{
		disconnectReason = "Disconnected";
		return true;
	}

	public virtual void Flush()
	{
	}

	public virtual void Disconnect(string reason, bool sendReasonToServer = true)
	{
	}

	protected void OnDisconnected(string str)
	{
		if (callbackHandler != null)
		{
			callbackHandler.OnClientDisconnected(str);
		}
	}

	public Networkable CreateNetworkable(NetworkableId networkID, uint networkGroup)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		Networkable networkable = Pool.Get<Networkable>();
		networkable.ID = networkID;
		networkable.SwitchGroup(visibility.Get(networkGroup));
		return networkable;
	}

	public void DestroyNetworkable(ref Networkable networkable)
	{
		networkable.Destroy();
		Pool.Free<Networkable>(ref networkable);
	}

	public void SetupNetworkable(Networkable net)
	{
		net.cl = this;
	}

	public virtual int GetLastPing()
	{
		return 0;
	}

	protected override bool TrySplitBatchedPacket(NetRead batch)
	{
		if (batch.PeekPacketID() != 169)
		{
			return false;
		}
		byte[] item = batch.GetBuffer().Buffer;
		batch.Position = 1L;
		while (batch.Unread > 0)
		{
			int num = (int)batch.VarUInt32();
			if (num <= 0 || num > batch.Unread)
			{
				Debug.LogWarning((object)$"Dropping the rest of a batch packet with an invalid packet length of {num}b");
				break;
			}
			NetRead netRead = Pool.Get<NetRead>();
			netRead.Start(batch.connection, batch.guid, batch.ipaddress, new Span<byte>(item, (int)batch.Position, num));
			batch.Position += num;
			EnqueueOrProcessRead(netRead);
		}
		batch.RemoveReference();
		return true;
	}

	protected override PendingRead ParseRead(NetRead read)
	{
		Message.Type type = (Message.Type)(read.PeekPacketID() - 140);
		if (type != Message.Type.Approved && type != Message.Type.Entities)
		{
			return new PendingRead(read);
		}
		if (read.connection != null && read.guid != read.connection.guid)
		{
			return new PendingRead(read);
		}
		Approval val = null;
		Entity entity = null;
		uint entityUpdateIndex = 0u;
		try
		{
			read.Position = 1L;
			if (type == Message.Type.Approved)
			{
				val = read.Proto<Approval>((Approval)null);
				if (read.connection != null)
				{
					read.connection.encryptionLevel = val.encryption;
				}
			}
			else
			{
				entityUpdateIndex = read.UInt32();
				entity = read.Proto<Entity>((Entity)null);
			}
		}
		catch (Exception ex)
		{
			Debug.LogException(ex);
		}
		finally
		{
			read.Position = 0L;
		}
		return new PendingRead(read, val, entity, entityUpdateIndex);
	}

	public bool StartRecording(string targetFilename, IDemoHeader header)
	{
		return Connection.StartRecording(targetFilename, header);
	}

	public void StopRecording()
	{
		Connection.StopRecording();
	}
}
