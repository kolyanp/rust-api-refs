using System;
using Unity.Collections;
using UnityEngine;

public class MeshPaintable3D : BaseMeshPaintable
{
	[ClientVar(Help = "(Generated) Scale multiplier for the mesh paint brush size when painting on a 3D paintable surface")]
	public static float brushScale = 2f;

	[ClientVar(Help = "(Generated) Scale multiplier for the UV buffer texture used when projecting paint onto a 3D surface; higher values improve paint resolution")]
	public static float uvBufferScale = 2f;

	public int uvChannel = 1;

	public string replacementTextureName = "_MainTex";

	public int textureWidth = 256;

	public int textureHeight = 256;

	public MeshPaintable3DManager manager;

	public int objectId;

	[NonSerialized]
	public NativeArray<Color32> colorSource;

	[NonSerialized]
	public Texture2D colorSourceMask;

	[NonSerialized]
	public bool filterStamp;

	[NonSerialized]
	public bool fadeByFacing;

	[NonSerialized]
	public bool fadeByDepth;

	[NonSerialized]
	public int seamPadding;

	public bool enforceObjectId;
}
