using Unity.Mathematics;

namespace Facepunch.MarchingCubes;

internal struct MergeVertex
{
	public float3 Position;

	public float3 Facing;

	public float3 Normal;

	public float Curvature;

	public int3 Cube;

	public int MergedInto;

	public int PatchOf;

	public bool OnCrease;
}
