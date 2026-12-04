using Rust.RenderPipeline.Runtime.PostProcessing.VolumeComponents;
using UnityEngine.Rendering;

public class BlurManager : SingletonComponent<BlurManager>
{
	public Volume postProcessVolumeRRP;

	public VolumeProfile standardBlurProfileRRP;

	public VolumeProfile heavyBlurProfileRRP;

	public VolumeProfile uiBlurProfileRRP;

	private BlurOptimized uiBlurSettings;
}
