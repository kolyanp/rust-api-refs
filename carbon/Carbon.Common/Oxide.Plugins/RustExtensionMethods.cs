using System;

namespace Oxide.Plugins;

public static class RustExtensionMethods
{
	[Obsolete("[Oxide] BasePlayer.userID is a ulong now, remove .Get(). This shim will be removed on 2027-07-01")]
	public static ulong Get(this ulong value)
	{
		return value;
	}

	[Obsolete("[Oxide] EntityRealm.entityList is no longer a HiddenValue, remove .Get(). This shim will be removed on 2027-07-01")]
	public static ListDictionary<NetworkableId, BaseNetworkable> Get(this ListDictionary<NetworkableId, BaseNetworkable> list)
	{
		return list;
	}
}
