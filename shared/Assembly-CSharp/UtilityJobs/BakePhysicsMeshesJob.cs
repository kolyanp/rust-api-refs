using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

namespace UtilityJobs;

[BurstCompile]
internal struct BakePhysicsMeshesJob : IJobParallelFor
{
	public ReadOnly<EntityId> MeshIds;

	public ReadOnly<bool> Convex;

	public void Execute(int index)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		if (!(MeshIds[index] == EntityId.op_Implicit(0)))
		{
			Physics.BakeMesh(MeshIds[index], Convex[index]);
		}
	}
}
