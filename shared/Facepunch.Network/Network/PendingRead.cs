using ProtoBuf;

namespace Network;

public readonly struct PendingRead
{
	public readonly NetRead Read;

	public readonly Approval Approval;

	public readonly Entity Entity;

	public readonly uint EntityUpdateIndex;

	public int Length => (int)Read.Length;

	public PendingRead(NetRead read, Approval approval = null, Entity entity = null, uint entityUpdateIndex = 0u)
	{
		Read = read;
		Approval = approval;
		Entity = entity;
		EntityUpdateIndex = entityUpdateIndex;
	}
}
