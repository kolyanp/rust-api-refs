using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

public readonly struct MarchVertex(float3 position, float3 normal, float curvature)
{
	public readonly float3 position = position;

	public readonly float3 normal = normal;

	public readonly float curvature = curvature;
}
