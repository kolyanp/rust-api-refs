using System;
using ConVar;

namespace Rust.Ai.Gen2;

[Serializable]
public class Trans_IsNavmeshReady : FSMTransitionBase
{
	protected override bool EvaluateInternal(ref FSMPayload payload)
	{
		using (TimeWarning.New("Trans_IsNavmeshReady"))
		{
			if (!AI.move)
			{
				return false;
			}
			if (!Agent.IsNavMeshBuilt)
			{
				return false;
			}
			return Agent.isOnNavMesh;
		}
	}
}
