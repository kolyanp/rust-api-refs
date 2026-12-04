using System;
using Rust.RenderPipeline.Runtime;
using UnityEngine;
using UnityEngine.Rendering;

[Serializable]
[VolumeComponentMenu("RRP/Depth of Field")]
[SupportedOnRenderPipeline(typeof(RustRenderPipelineAsset))]
public class DepthOfFieldVolumeComponent : VolumeComponent, IPostProcessComponent
{
	public FloatParameter focalLength = new FloatParameter(10f, false);

	public FloatParameter focalSize = new FloatParameter(0.05f, false);

	public FloatParameter aperture = new FloatParameter(11.5f, false);

	[Range(0f, 3f)]
	public FloatParameter anamorphicSqueeze = new FloatParameter(0f, false);

	[Range(0f, 1f)]
	public FloatParameter anamorphicBarrel = new FloatParameter(0f, false);

	[Range(0f, 2f)]
	public FloatParameter anamorphicSwirl = new FloatParameter(0f, false);

	public FloatParameter maxBlurSize = new FloatParameter(2f, false);

	public BoolParameter highResolution = new BoolParameter(true, false);

	public BoolParameter enabled = new BoolParameter(false, false);

	public DOFBlurSampleCountParameter_RRP blurSampleCount = new DOFBlurSampleCountParameter_RRP
	{
		value = DOFBlurSampleCount_RRP.Low
	};

	public Transform focalTransform;

	public bool IsActive()
	{
		if (base.active)
		{
			return ((VolumeParameter<bool>)(object)enabled).value;
		}
		return false;
	}

	public DepthOfFieldVolumeComponent()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected Obj, but got Unknown
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected Obj, but got Unknown
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected Obj, but got Unknown
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Expected Obj, but got Unknown
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Expected Obj, but got Unknown
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Expected Obj, but got Unknown
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Expected Obj, but got Unknown
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Expected Obj, but got Unknown
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Expected Obj, but got Unknown
	}
}
