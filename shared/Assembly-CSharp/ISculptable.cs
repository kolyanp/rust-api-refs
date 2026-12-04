using Facepunch.MarchingCubes;
using Unity.Mathematics;
using UnityEngine;

public interface ISculptable
{
	SDFSet SDFSet { get; }

	Vector3Int GridResolution { get; }

	float3 GridOffset { get; }

	float GridScale { get; }

	GameObjectRef BasePlate { get; }

	BaseNetworkable SculptEntity { get; }

	void ResetToDefault(SDFSet set);

	bool CanUpdateSculpture(BasePlayer player, bool ignoreLock = false);
}
