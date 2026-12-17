using UnityEngine;

public struct CrosshairHitAnimation
{
	private const float HitDuration = 0.05f;

	private const float KillDuration = 0.15f;

	private const float HitStartGrowth = 1.5f;

	private const float KillStartGrowth = 3f;

	private const float KillScale = 1.5f;

	private const float FadeOutDuration = 0.1f;

	private const float EndGrowth = 1.5f;

	private const float SpreadPerGrowth = 33.941124f;

	private float startTime;

	private bool kill;

	private bool playing;

	public void Play(Crosshair.HitKind kind, float time)
	{
		kill = kind == Crosshair.HitKind.Kill;
		startTime = time;
		playing = true;
	}

	public bool Evaluate(float time, out float alpha, out float spread, out float scale)
	{
		bool result = Evaluate(time, out alpha, out var growth);
		spread = (growth - 1f) * 33.941124f;
		scale = (kill ? 1.5f : 1f);
		return result;
	}

	private bool Evaluate(float time, out float alpha, out float growth)
	{
		alpha = 0f;
		growth = 1.5f;
		if (!playing)
		{
			return false;
		}
		float num = (kill ? 0.15f : 0.05f);
		float num2 = (kill ? 3f : 1.5f);
		float num3 = time - startTime;
		if (num3 < num)
		{
			growth = Mathf.Lerp(num2, 1f, alpha = Mathf.Clamp01(num3 / num));
		}
		else if (num3 < num * 2f)
		{
			alpha = 1f;
			growth = 1f;
		}
		else
		{
			if (!(num3 < num * 2f + 0.1f))
			{
				playing = false;
				return false;
			}
			float num4 = (num3 - num * 2f) / 0.1f;
			alpha = 1f - num4;
			growth = Mathf.Lerp(1f, 1.5f, num4);
		}
		return true;
	}
}
