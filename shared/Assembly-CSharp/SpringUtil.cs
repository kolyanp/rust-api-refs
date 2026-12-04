using System;
using UnityEngine;

public class SpringUtil
{
	public static void SimpleDampedSpring(ref Vector3 val, ref Vector3 velocity, Vector3 targetValue, float dampening, float frequency, float delta)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		SimpleDampedSpring(ref val.x, ref velocity.x, targetValue.x, dampening, frequency, delta);
		SimpleDampedSpring(ref val.y, ref velocity.y, targetValue.y, dampening, frequency, delta);
		SimpleDampedSpring(ref val.z, ref velocity.z, targetValue.z, dampening, frequency, delta);
	}

	public static void SimpleDampedSpring(ref float val, ref float velocity, float targetValue, float dampening, float frequency, float delta)
	{
		float num = 1f + 2f * delta * dampening * frequency;
		float num2 = frequency * frequency;
		float num3 = delta * num2;
		float num4 = delta * num3;
		float num5 = 1f / (num + num4);
		float num6 = num * val + delta * velocity + num4 * targetValue;
		float num7 = velocity + num3 * (targetValue - val);
		val = num6 * num5;
		velocity = num7 * num5;
	}

	public static void DampedSpring(ref float val, ref float velocity, float targetValue, float reductionAmount, float reductionDuration, float frequency, float delta)
	{
		float num = FrequencyInHertz(frequency);
		float dampening = DampeningInDuration(reductionAmount, reductionDuration, num);
		SimpleDampedSpring(ref val, ref velocity, targetValue, dampening, num, delta);
	}

	public static void DampedSpring(ref Vector3 val, ref Vector3 velocity, Vector3 targetValue, float reductionAmount, float reductionDuration, float frequency, float delta)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		float num = FrequencyInHertz(frequency);
		float dampening = DampeningInDuration(reductionAmount, reductionDuration, num);
		SimpleDampedSpring(ref val.x, ref velocity.x, targetValue.x, dampening, num, delta);
		SimpleDampedSpring(ref val.y, ref velocity.y, targetValue.y, dampening, num, delta);
		SimpleDampedSpring(ref val.z, ref velocity.z, targetValue.z, dampening, num, delta);
	}

	public static AnimationCurve BakeSpringCurve(float dampening, float frequency, float duration)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Expected Obj, but got Unknown
		AnimationCurve val = new AnimationCurve();
		float val2 = 0f;
		float velocity = 0f;
		for (int i = 0; i < 30; i++)
		{
			val.AddKey((float)i / 30f, val2);
			for (int j = 0; j < 4; j++)
			{
				SimpleDampedSpring(ref val2, ref velocity, 1f, dampening, frequency, duration / 120f);
			}
		}
		val.AddKey(1f, 1f);
		return val;
	}

	public static float KickForPeak(float peak, float dampening, float frequency)
	{
		float num = Mathf.Min(dampening, 0.999f);
		float num2 = Mathf.Sqrt(1f - num * num);
		return peak * frequency / Mathf.Exp((0f - num) / num2 * Mathf.Atan2(num2, num));
	}

	private static float FrequencyInHertz(float rawFrequency)
	{
		return MathF.PI * 2f * rawFrequency;
	}

	private static float DampeningInDuration(float reductionRate, float duration, float freqHertz)
	{
		float num = Mathf.Log(reductionRate);
		float num2 = freqHertz * (0f - duration);
		return num / num2;
	}
}
