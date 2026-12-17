using Unity.Mathematics;
using UnityEngine;

[CreateAssetMenu(menuName = "Rust/Sculpting/Sculpt SDF", fileName = "sculpt.sdf")]
public class SculptSdfAsset : ScriptableObject
{
	public Vector3Int Resolution = new Vector3Int(32, 32, 32);

	public Vector3 GridOffset;

	public float GridScale = 0.005f;

	[Tooltip("How far below the original surface a carve may reach, as a fraction of the model's smallest half-thickness")]
	[Range(0f, 1f)]
	public float MaxCarveDepth = 0.5f;

	[Tooltip("What carving can never go below: the model inset by Max Carve Depth, or a capsule or box about that inset's size along its longest axis")]
	public SculptProtectionShape ProtectionShape;

	[HideInInspector]
	public byte[] DefaultField;

	[HideInInspector]
	public byte[] ProtectionField;

	[HideInInspector]
	public int3 FloodFillSeed;

	[HideInInspector]
	public float CarveLimit;

	[HideInInspector]
	public Texture3D DepthTexture;

	public Mesh SourceMesh;

	[Tooltip("The same model as Source Mesh, placed and scaled the way third person and the dropped world model show it")]
	public Mesh WorldMesh;

	[Tooltip("How many mip levels finer the grid is than all but the viewmodel's rock need: third person and the dropped world model draw the carve that many mips down, and the viewmodel's hands feel it at that size")]
	[Range(0f, 2f)]
	public int DetailMips;

	[HideInInspector]
	public Vector3 WorldPosition;

	[HideInInspector]
	public Quaternion WorldRotation = Quaternion.identity;

	[HideInInspector]
	public float WorldScale = 1f;

	public bool IsBaked
	{
		get
		{
			if (DefaultField != null && DefaultField.Length == CellCount && ProtectionField != null)
			{
				return ProtectionField.Length == CellCount;
			}
			return false;
		}
	}

	public int CellCount => Resolution.x * Resolution.y * Resolution.z;

	public float3 ModelOriginInGrid
	{
		get
		{
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			return float3.op_Implicit(new int3(Resolution.x, Resolution.y, Resolution.z)) * 0.5f + float3.op_Implicit(GridOffset);
		}
	}

	public SculptSdfAsset()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
	}
}
