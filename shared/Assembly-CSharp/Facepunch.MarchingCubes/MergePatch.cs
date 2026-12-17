using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

internal struct MergePatch
{
	public float3 Position;

	public float3 Normal;

	public float3 Facing;

	public float Curvature;

	public int Count;

	public bool Rejected;

	public byte FoldedIn;
}
