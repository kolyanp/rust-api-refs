using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_StoreTileAccent : MonoBehaviour
{
	private const int SampleSize = 32;

	private const int HueBins = 24;

	private const float MinVividness = 0.04f;

	[SerializeField]
	private HttpImage icon;

	[SerializeField]
	private Graphic target;

	[Tooltip("For icons without a clear colour, like glass or bare metal")]
	[SerializeField]
	private Color neutral = new Color(0.55f, 0.55f, 0.55f, 1f);

	[SerializeField]
	private float saturation = 0.65f;

	[SerializeField]
	private float brightness = 0.8f;

	[SerializeField]
	private float fadeDuration = 0.3f;

	private static readonly Dictionary<string, Color> CachedAccents = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase);

	private string requestedUrl;

	private Coroutine fade;

	private void OnEnable()
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		icon.OnImageLoaded += OnIconLoaded;
		if (icon.HasLoaded && TryGetIconTexture(out var iconTexture))
		{
			RequestAccent(iconTexture);
		}
	}

	private void OnDisable()
	{
		icon.OnImageLoaded -= OnIconLoaded;
		requestedUrl = null;
	}

	private void OnIconLoaded(Texture2D texture, Sprite sprite)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		if (TryGetIconTexture(out var iconTexture) && (Object)(object)iconTexture.Texture == (Object)(object)texture)
		{
			RequestAccent(iconTexture);
		}
	}

	private bool TryGetIconTexture(out TextureCacheValue iconTexture)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		if (HttpImage.TextureCache.TryGetValue(new TextureCacheKey(icon), out iconTexture))
		{
			return (Object)(object)iconTexture.Texture != (Object)null;
		}
		return false;
	}

	private void RequestAccent(TextureCacheValue iconTexture)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		string url = icon.Url;
		requestedUrl = url;
		if (CachedAccents.TryGetValue(url, out var value))
		{
			FadeTo(value);
			return;
		}
		if (iconTexture.IsAsset || !SystemInfo.supportsAsyncGPUReadback)
		{
			FadeTo(neutral);
			return;
		}
		RenderTexture sample = RenderTexture.GetTemporary(32, 32, 0, (RenderTextureFormat)0);
		RenderTexture active = RenderTexture.active;
		Graphics.Blit((Texture)(object)iconTexture.Texture, sample);
		RenderTexture.active = active;
		AsyncGPUReadback.Request((Texture)(object)sample, 0, (Action<AsyncGPUReadbackRequest>)((AsyncGPUReadbackRequest request) =>
		{
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			RenderTexture.ReleaseTemporary(sample);
			Color val = (request.hasError ? neutral : PickAccent(request.GetData<Color32>(0)));
			if (!request.hasError)
			{
				CachedAccents[url] = val;
			}
			if ((Object)(object)this != (Object)null && requestedUrl == url)
			{
				FadeTo(val);
			}
		}));
	}

	private void FadeTo(Color accent)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)target == (Object)null))
		{
			if (fade != null)
			{
				((MonoBehaviour)this).StopCoroutine(fade);
			}
			fade = ((MonoBehaviour)this).StartCoroutine(Fade(target.color, accent));
		}
	}

	private IEnumerator Fade(Color from, Color to)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		for (float progress = 0f; progress < 1f; progress += Time.deltaTime / fadeDuration)
		{
			target.color = Color.Lerp(from, to, progress);
			yield return null;
		}
		target.color = to;
		fade = null;
	}

	private Color PickAccent(NativeArray<Color32> pixels)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0199: Unknown result type (might be due to invalid IL or missing references)
		//IL_019e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		float[] array = new float[24];
		Vector3[] array2 = new Vector3[24];
		float num = 0f;
		int num2 = 0;
		Enumerator<Color32> enumerator = pixels.GetEnumerator();
		try
		{
			float num3 = default;
			float num4 = default;
			float num5 = default;
			while (enumerator.MoveNext())
			{
				Color32 current = enumerator.Current;
				if (current.a >= 128)
				{
					num2++;
					Color.RGBToHSV(Color32.op_Implicit(current), ref num3, ref num4, ref num5);
					if (!(num4 < 0.2f) && !(num5 < 0.2f))
					{
						float num6 = num4 * num4 * num5;
						int num7 = Mathf.Min((int)(num3 * 24f), 23);
						array[num7] += num6;
						ref Vector3 reference = ref array2[num7];
						reference += new Vector3((float)(int)current.r, (float)(int)current.g, (float)(int)current.b) * num6;
						num += num6;
					}
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		if (num2 == 0 || num / (float)num2 < 0.04f)
		{
			return neutral;
		}
		int num8 = 0;
		float num9 = 0f;
		for (int i = 0; i < 24; i++)
		{
			float num10 = array[i] + array[(i + 1) % 24] + array[(i + 24 - 1) % 24];
			if (num10 > num9)
			{
				num9 = num10;
				num8 = i;
			}
		}
		Vector3 val = Vector3.zero;
		float num11 = 0f;
		for (int j = -1; j <= 1; j++)
		{
			int num12 = (num8 + j + 24) % 24;
			val += array2[num12];
			num11 += array[num12];
		}
		Vector3 val2 = val / (num11 * 255f);
		float num13 = default;
		float num14 = default;
		float num15 = default;
		Color.RGBToHSV(new Color(val2.x, val2.y, val2.z), ref num13, ref num14, ref num15);
		return Color.HSVToRGB(num13, saturation, brightness);
	}

	public UI_StoreTileAccent()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
	}
}
