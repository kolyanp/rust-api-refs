using System;
using UnityEngine;

[Serializable]
public struct SpringSettings(float damping, float frequency)
{
	[Tooltip("Below 1 overshoots and wobbles, 1 settles without overshooting")]
	public float Damping = damping;

	[Tooltip("Higher is quicker")]
	public float Frequency = frequency;

	public bool Step(ref float value, ref float velocity, float target, float delta)
	{
		SpringUtil.SimpleDampedSpring(ref value, ref velocity, target, Damping, Frequency, delta);
		if (Mathf.Abs(value - target) > 0.001f || Mathf.Abs(velocity) > 0.001f)
		{
			return true;
		}
		value = target;
		velocity = 0f;
		return false;
	}

	public bool Step(ref Vector3 value, ref Vector3 velocity, Vector3 target, float delta)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		bool flag = Step(ref value.x, ref velocity.x, target.x, delta);
		bool flag2 = Step(ref value.y, ref velocity.y, target.y, delta);
		bool flag3 = Step(ref value.z, ref velocity.z, target.z, delta);
		return flag | flag2 | flag3;
	}

	public float KickFor(float peak)
	{
		return SpringUtil.KickForPeak(peak, Damping, Frequency);
	}
}
