using UnityEngine;

namespace Rust.Rendering.IndirectInstancing;

[DefaultExecutionOrder(-1250)]
public class IndirectInstancingCamera : SingletonComponent<IndirectInstancingCamera>
{
	[Tooltip("Shaders that natively support Indirect Instancing")]
	public Shader[] supportedShaders;

	[Tooltip("Shader to use when rendering with BatchRendererGroup")]
	public Shader batchRendererGroupShader;
}
