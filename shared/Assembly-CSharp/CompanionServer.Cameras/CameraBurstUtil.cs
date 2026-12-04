using System.Runtime.CompilerServices;
using UnityEngine;

namespace CompanionServer.Cameras;

internal static class CameraBurstUtil
{
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public static EntityId GetColliderId(this RaycastHit hit)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		return hit.colliderEntityId;
	}

	public static Collider GetCollider(EntityId colliderEntityId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		Object val = Resources.EntityIdToObject(colliderEntityId);
		return (Collider)(object)((val is Collider) ? val : null);
	}
}
