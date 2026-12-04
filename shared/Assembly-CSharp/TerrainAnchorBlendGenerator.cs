using System.Collections.Generic;
using UnityEngine;

public class TerrainAnchorBlendGenerator : MonoBehaviour, IEditorComponent
{
	[Tooltip("Blend strength of the outermost ring")]
	[Range(0.01f, 0.5f)]
	public float EdgeBlend = 0.15f;

	[Tooltip("Blend strength of the innermost ring. The core grid covers everything blended more strongly")]
	[Range(0.5f, 1f)]
	public float CoreBlend = 0.95f;

	[Min(2f)]
	public int Rings = 4;

	[Tooltip("Metres between anchors along each ring")]
	public float Spacing = 24f;

	[Tooltip("Metres between anchors in the core grid")]
	public float CoreSpacing = 40f;

	[Tooltip("Shorter rings are small islands of blend and get no anchors")]
	public float MinRingLength = 48f;

	[Tooltip("Metres between blend samples when tracing rings")]
	[Range(0.25f, 4f)]
	public float SampleStep = 1f;

	[Header("TerrainAnchor Settings")]
	[Tooltip("Steepest bank, in degrees, the blend may create where the reshaped ground meets the hillside")]
	[Range(10f, 60f)]
	public float BankAngle = 35f;

	[Tooltip("How far the terrain may drop below the underside of a mesh on partial blend")]
	public float MaxGap = 1f;

	[Tooltip("Upper limit on any anchor's tolerance")]
	public float CoreExtents = 48f;

	[HideInInspector]
	public List<TerrainAnchor> GeneratedAnchors = new List<TerrainAnchor>();
}
