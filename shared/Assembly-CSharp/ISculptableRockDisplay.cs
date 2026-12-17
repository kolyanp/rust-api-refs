using UnityEngine;

public interface ISculptableRockDisplay
{
	MeshFilter[] LodFilters { get; }

	LODGroup LodGroup { get; }

	bool InWorldSpace { get; }

	void OnCarveShown();
}
