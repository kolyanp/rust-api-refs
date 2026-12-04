using UnityEngine.AI;

namespace Rust.Ai.Gen2.Nav;

public struct NavHit
{
	public NavVector3 position;

	public NavVector3 normal;

	public float distance;

	public int mask;

	public bool hit;

	public NavMeshHit ToUnity()
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		NavMeshHit result = default;
		result.position = position.Value;
		result.normal = normal.Value;
		result.distance = distance;
		result.mask = mask;
		result.hit = hit;
		return result;
	}
}
