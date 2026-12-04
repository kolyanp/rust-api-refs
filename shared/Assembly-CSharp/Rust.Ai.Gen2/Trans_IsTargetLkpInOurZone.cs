using UnityEngine;

namespace Rust.Ai.Gen2;

public class Trans_IsTargetLkpInOurZone : FSMTransitionBase
{
	private NpcZoneComponent _npcZoneComponent;

	private NpcZoneComponent NpcZoneComponent => _npcZoneComponent ?? (_npcZoneComponent = ((Component)Owner).GetComponent<NpcZoneComponent>());

	protected override bool EvaluateInternal(ref FSMPayload payload)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		using (TimeWarning.New("Trans_IsTargetLkpInOurZone"))
		{
			if (!Senses.FindTargetLKP(out var lkp))
			{
				return false;
			}
			return NpcZoneComponent.IsPointInsideZone(lkp);
		}
	}
}
