using UnityEngine;

public class SculptableRockWorldModel : MonoBehaviour, IClientComponent, IItemWorldModel, ISculptableRockDisplay
{
	[SerializeField]
	private MeshFilter[] lodFilters;

	[SerializeField]
	private LODGroup lodGroup;

	MeshFilter[] ISculptableRockDisplay.LodFilters => lodFilters;

	LODGroup ISculptableRockDisplay.LodGroup => lodGroup;

	bool ISculptableRockDisplay.InWorldSpace => true;

	void ISculptableRockDisplay.OnCarveShown()
	{
	}
}
