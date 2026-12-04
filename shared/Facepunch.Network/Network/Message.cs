using Facepunch;
using ProtoBuf;

namespace Network;

public class Message : IPooled
{
	public enum Type : byte
	{
		First = 0,
		Welcome = 1,
		Auth = 2,
		Approved = 3,
		Ready = 4,
		Entities = 5,
		EntityDestroy = 6,
		GroupChange = 7,
		GroupDestroy = 8,
		RPCMessage = 9,
		EntityPosition = 10,
		ConsoleMessage = 11,
		ConsoleCommand = 12,
		Effect = 13,
		DisconnectReason = 14,
		Tick = 15,
		Message = 16,
		RequestUserInformation = 17,
		GiveUserInformation = 18,
		GroupEnter = 19,
		GroupLeave = 20,
		VoiceData = 21,
		EAC = 22,
		EntityFlags = 23,
		World = 24,
		ConsoleReplicatedVars = 25,
		QueueUpdate = 26,
		SyncVar = 27,
		PackedSyncVar = 28,
		MessageBatch = 29,
		Last = MessageBatch,
		Count = 30
	}

	public static readonly bool[] EncryptionPerType = new bool[31]
	{
		false, false, false, false, false, true, true, true, true, true,
		true, true, true, true, true, true, true, false, false, true,
		true, true, false, true, false, false, false, true, true, true,
		false
	};

	public Type type;

	public BaseNetwork peer;

	public NetRead read;

	public Approval approval;

	public Entity entity;

	public uint entityUpdateIndex;

	public Connection connection => read.connection;

	void IPooled.LeavePool()
	{
	}

	void IPooled.EnterPool()
	{
		Approval val = approval;
		if (val != null)
		{
			val.Dispose();
		}
		approval = null;
		Entity val2 = entity;
		if (val2 != null)
		{
			val2.Dispose();
		}
		entity = null;
		entityUpdateIndex = 0u;
		read = null;
		peer = null;
		type = Type.First;
	}
}
