using Unity.Burst;
using Unity.Jobs;
using UnityEngine;

namespace UtilityJobs;

[BurstCompile]
internal struct BakePhysicsMeshJob : IJob
{
	public EntityId MeshId;

	public bool Convex;

	public void Execute()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		Physics.BakeMesh(MeshId, Convex);
	}
}
