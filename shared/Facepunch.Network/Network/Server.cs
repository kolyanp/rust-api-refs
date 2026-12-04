using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using Facepunch;
using Network.Visibility;
using Oxide.Core;
using UnityEngine;

namespace Network;

public abstract class Server : BaseNetwork
{
	public static bool BatchPackets = true;

	public static int MaxBatchBytes = 1100;

	private readonly List<Connection> batchedConnections = new List<Connection>();

	private bool isBatching;

	public static ulong MaxPacketsPerSecond = 1500uL;

	public static int MaxConnectionsPerIP = 5;

	public static int MaxReceiveTime = 20;

	public static bool LogInvalidPacketLengths = false;

	public static int MaxReadQueueLength = 5000;

	public static int MaxWriteQueueLength = 5000;

	public static int MaxDecryptQueueLength = 5000;

	public static int MaxReadQueueBytes = 524288000;

	public static int MaxWriteQueueBytes = 524288000;

	public static int MaxDecryptQueueBytes = 524288000;

	public static int MaxMainThreadWait = 100;

	public static int MaxReadThreadWait = 100;

	public static int MaxWriteThreadWait = 100;

	public static int MaxDecryptThreadWait = 100;

	public string ip = "";

	public int port = 5678;

	public int maxConnections = 1024;

	public bool compressionEnabled;

	public bool logging;

	public bool secure = true;

	public int encryption = 2;

	public Manager visibility;

	public IServerCallback callbackHandler;

	public static readonly DefaultSubscriberStrategy DefaultSubscriberStrategy = new DefaultSubscriberStrategy();

	public bool debug;

	private readonly ConcurrentQueue<(Connection connection, string reason)> pendingKicks = new ConcurrentQueue<(Connection, string)>();

	internal ulong lastValueGiven = 1024uL;

	public List<Connection> connections = new List<Connection>();

	private Dictionary<ulong, Connection> connectionByGUID = new Dictionary<ulong, Connection>();

	private Dictionary<string, List<Connection>> connectionsByIP = new Dictionary<string, List<Connection>>();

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

	public virtual string ProtocolId => "none";

	public void StartBatching()
	{
		if (IsConnected())
		{
			if (BaseNetwork.Multithreading)
			{
				EnqueueWrite(PendingWrite.StartBatching);
			}
			else
			{
				SetBatching(enabled: true);
			}
		}
	}

	public void StopBatching()
	{
		if (IsConnected())
		{
			if (BaseNetwork.Multithreading)
			{
				EnqueueWrite(PendingWrite.StopBatching);
			}
			else
			{
				SetBatching(enabled: false);
			}
		}
	}

	protected override void SetBatching(bool enabled)
	{
		isBatching = enabled;
		if (!enabled)
		{
			SendBatches();
		}
	}

	public void SetEncryptionLevel(Connection connection, uint level)
	{
		if (BaseNetwork.Multithreading)
		{
			EnqueueWrite(PendingWrite.SetEncryptionLevel(connection, level));
		}
		else
		{
			ApplyEncryptionLevel(connection, level);
		}
	}

	protected override void ApplyEncryptionLevel(Connection connection, uint level)
	{
		SendBatch(ref connection.orderedBatch, connection);
		SendBatch(ref connection.unorderedBatch, connection);
		base.ApplyEncryptionLevel(connection, level);
	}

	protected abstract int SendWrite(NetWrite write, Connection connection);

	protected bool TryAddToBatch(NetWrite write, Connection connection)
	{
		if (write.sendImmediate || !isBatching)
		{
			return false;
		}
		if (!CanBatch(write))
		{
			SendBatchImmediately(ref connection.orderedBatch, connection);
			return false;
		}
		ref NetWrite reference = ref write.method == SendMethod.ReliableUnordered ? ref connection.unorderedBatch : ref connection.orderedBatch;
		int num = (int)write.Length;
		if (reference != null && reference.Length + num > MaxBatchBytes)
		{
			SendBatchImmediately(ref reference, connection);
		}
		if (reference == null)
		{
			reference = StartWrite();
			reference.PacketID(Message.Type.MessageBatch);
			reference.method = write.method;
			reference.channel = 0;
			reference.priority = Priority.Normal;
			if (!connection.isQueuedForBatchFlush)
			{
				connection.isQueuedForBatchFlush = true;
				batchedConnections.Add(connection);
			}
		}
		reference.VarUInt32((uint)num);
		reference.Bytes(write.GetBufferSpan());
		return true;
	}

	private static bool CanBatch(NetWrite write)
	{
		if (!BatchPackets)
		{
			return false;
		}
		if (write.method == SendMethod.Unreliable || write.channel != 0)
		{
			return false;
		}
		if (write.Length > MaxBatchBytes)
		{
			return false;
		}
		int num = write.PeekPacketID() - 140;
		if (num > 0 && num <= 29)
		{
			return Message.EncryptionPerType[num];
		}
		return false;
	}

	private void SendBatches()
	{
		for (int num = batchedConnections.Count - 1; num >= 0; num--)
		{
			NetWrite netWrite = batchedConnections[num].unorderedBatch ?? batchedConnections[num].orderedBatch;
			if (netWrite != null)
			{
				netWrite.priority = Priority.Immediate;
				break;
			}
		}
		foreach (Connection batchedConnection in batchedConnections)
		{
			SendBatch(ref batchedConnection.orderedBatch, batchedConnection);
			SendBatch(ref batchedConnection.unorderedBatch, batchedConnection);
			batchedConnection.isQueuedForBatchFlush = false;
		}
		batchedConnections.Clear();
	}

	private void SendBatchImmediately(ref NetWrite batch, Connection connection)
	{
		if (batch != null)
		{
			batch.priority = Priority.Immediate;
			SendBatch(ref batch, connection);
		}
	}

	private void SendBatch(ref NetWrite batch, Connection connection)
	{
		if (batch != null)
		{
			SendWrite(batch, connection);
			batch.RemoveReference();
			batch = null;
		}
	}

	public void Reset()
	{
		ResetUIDs();
	}

	public virtual bool Start(IServerCallback callbacks)
	{
		return true;
	}

	public virtual void Stop(string shutdownMsg)
	{
	}

	public virtual void Flush(Connection cn)
	{
	}

	public abstract void Disconnect(Connection cn);

	public abstract void Kick(Connection cn, string message, bool logfile = false);

	public void RequestKick(Connection connection, string reason)
	{
		if (Interlocked.CompareExchange(ref connection.kickPending, 1, 0) == 0)
		{
			pendingKicks.Enqueue((connection, reason));
		}
	}

	public void ProcessPendingKicks()
	{
		(Connection, string) result;
		while (pendingKicks.TryDequeue(out result))
		{
			if (result.Item1.active || result.Item1.connected)
			{
				Kick(result.Item1, result.Item2, result.Item1.connected);
			}
		}
	}

	public ulong GetLastUIDGiven()
	{
		return lastValueGiven;
	}

	public ulong TakeUID()
	{
		if (lastValueGiven == ulong.MaxValue)
		{
			Debug.LogError((object)"TakeUID - ran out of available UIDs! Cannot continue running this save file.");
			Stop("Stopping Server");
			while (true)
			{
				Thread.Sleep(100);
			}
		}
		if (lastValueGiven > 18446744073709550615uL)
		{
			Debug.LogError((object)("TakeUID - hitting ceiling limit! " + lastValueGiven));
		}
		else if (lastValueGiven > 18446744072859551615uL && lastValueGiven % 100000 == 0L)
		{
			Debug.LogError((object)("TakeUID - approaching ceiling limit! " + lastValueGiven));
		}
		lastValueGiven++;
		return lastValueGiven;
	}

	public void ReturnUID(ulong uid)
	{
	}

	public void RegisterUID(ulong uid)
	{
		if (uid > lastValueGiven)
		{
			lastValueGiven = uid;
		}
	}

	internal void ResetUIDs()
	{
		lastValueGiven = 1024uL;
	}

	public Networkable CreateNetworkable()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		Networkable networkable = Pool.Get<Networkable>();
		networkable.ID = new NetworkableId(TakeUID());
		networkable.sv = this;
		networkable.SubStrategy = DefaultSubscriberStrategy;
		return networkable;
	}

	public Networkable CreateNetworkable(NetworkableId uid)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		Networkable networkable = Pool.Get<Networkable>();
		networkable.ID = uid;
		networkable.sv = this;
		networkable.SubStrategy = DefaultSubscriberStrategy;
		RegisterUID(uid.Value);
		return networkable;
	}

	public void DestroyNetworkable(ref Networkable networkable)
	{
		networkable.Destroy();
		Pool.Free<Networkable>(ref networkable);
	}

	protected void OnDisconnected(string strReason, Connection cn)
	{
		if (cn != null)
		{
			cn.connected = false;
			cn.active = false;
			if (callbackHandler != null)
			{
				callbackHandler.OnDisconnected(strReason, cn);
			}
			Interface.CallHook("OnClientDisconnected", cn, strReason);
			RemoveConnection(cn);
		}
	}

	protected Connection FindConnection(ulong guid)
	{
		if (connectionByGUID.TryGetValue(guid, out var value))
		{
			return value;
		}
		return null;
	}

	protected void OnNewConnection(ulong guid, string ipaddress)
	{
		if (!string.IsNullOrEmpty(ipaddress) && !(ipaddress == "UNASSIGNED_SYSTEM_ADDRESS"))
		{
			Connection connection = new Connection();
			connection.guid = guid;
			connection.ipaddress = ipaddress;
			connection.active = true;
			OnNewConnection(connection);
		}
	}

	protected void OnNewConnection(Connection connection)
	{
		connection.connectionTime = TimeEx.realtimeSinceStartup;
		connections.Add(connection);
		connectionByGUID.Add(connection.guid, connection);
		if (LimitConnectionsPerIP())
		{
			string key = connection.IPAddressWithoutPort();
			if (!connectionsByIP.TryGetValue(key, out var value))
			{
				connectionsByIP.Add(key, value = Pool.Get<List<Connection>>());
			}
			value.Add(connection);
			if (value.Count > MaxConnectionsPerIP)
			{
				Kick(connection, "Too many connections from this IP");
				return;
			}
		}
		NetWrite netWrite = StartWrite();
		netWrite.PacketID(Message.Type.RequestUserInformation);
		netWrite.Send(new SendInfo(connection));
	}

	protected void RemoveConnection(Connection connection)
	{
		if (LimitConnectionsPerIP())
		{
			string key = connection.IPAddressWithoutPort();
			if (connectionsByIP.TryGetValue(key, out var value))
			{
				value.Remove(connection);
			}
			if (value != null && value.Count == 0)
			{
				connectionsByIP.Remove(key);
				Pool.FreeUnmanaged<Connection>(ref value);
			}
		}
		connectionByGUID.Remove(connection.guid);
		connections.Remove(connection);
		connection.OnDisconnected();
	}

	public virtual bool LimitConnectionsPerIP()
	{
		return true;
	}

	public virtual int GetAveragePing(Connection connection)
	{
		return 0;
	}
}
