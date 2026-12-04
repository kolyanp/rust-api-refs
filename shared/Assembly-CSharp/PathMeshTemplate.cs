using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class PathMeshTemplate
{
	private static Quaternion rot90 = Quaternion.Euler(0f, 90f, 0f);

	public MeshCache.Data[] srcData;

	public float normalSmoothing;

	public bool snapToTerrain;

	public bool snapStartToTerrain;

	public bool snapEndToTerrain;

	public bool scaleWidthWithLength;

	public bool topAligned;

	public bool pivotAligned;

	public int roundVertices;

	public PathList PathList;

	public TerrainHeightMap heightmap;

	public Vector3 Position;

	public Vector3 origin;

	public int stepIndex;

	public int segmentCount;

	public float stepSize;

	public MeshDataArray[] dstData;

	public Mesh[] outputMeshes;

	public void DestroyMeshes()
	{
		for (int i = 0; i < outputMeshes.Length; i++)
		{
			Mesh val = outputMeshes[i];
			if (!((Object)(object)val == (Object)null))
			{
				Object.Destroy((Object)(object)val);
				outputMeshes[i] = null;
			}
		}
	}

	public void IntegrateMainThread()
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < outputMeshes.Length; i++)
		{
			Mesh val = outputMeshes[i];
			if (!((Object)(object)val == (Object)null))
			{
				Mesh.ApplyAndDisposeWritableMeshData(dstData[i], val, (MeshUpdateFlags)0);
				val.RecalculateBounds();
				val.RecalculateUVDistributionMetrics(1E-09f);
			}
		}
	}

	private void PreJob(int[] filter)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected Obj, but got Unknown
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		for (int i = 0; i < outputMeshes.Length; i++)
		{
			if (filter == null || filter.Length == 0 || Array.IndexOf(filter, i) != -1)
			{
				Mesh val = new Mesh();
				outputMeshes[i] = val;
				dstData[i] = Mesh.AllocateWritableMeshData(srcData[i].submeshes.Length);
			}
		}
	}

	public void Generate()
	{
		GenerateCertainLODs();
	}

	public void GenerateCertainLODs(params int[] filter)
	{
		PreJob(filter);
		GenerateImpl();
		IntegrateMainThread();
	}

	private void GenerateImpl()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_053e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0222: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_0240: Unknown result type (might be due to invalid IL or missing references)
		//IL_0247: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0273: Unknown result type (might be due to invalid IL or missing references)
		//IL_027a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0300: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Unknown result type (might be due to invalid IL or missing references)
		//IL_0307: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_032c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0330: Unknown result type (might be due to invalid IL or missing references)
		//IL_0335: Unknown result type (might be due to invalid IL or missing references)
		//IL_033a: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0340: Unknown result type (might be due to invalid IL or missing references)
		//IL_0345: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_037c: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0382: Unknown result type (might be due to invalid IL or missing references)
		//IL_0387: Unknown result type (might be due to invalid IL or missing references)
		//IL_038c: Unknown result type (might be due to invalid IL or missing references)
		//IL_038e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0390: Unknown result type (might be due to invalid IL or missing references)
		//IL_0394: Unknown result type (might be due to invalid IL or missing references)
		//IL_0399: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Unknown result type (might be due to invalid IL or missing references)
		//IL_035c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0370: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0418: Unknown result type (might be due to invalid IL or missing references)
		//IL_041b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0420: Unknown result type (might be due to invalid IL or missing references)
		//IL_0425: Unknown result type (might be due to invalid IL or missing references)
		//IL_0427: Unknown result type (might be due to invalid IL or missing references)
		//IL_0429: Unknown result type (might be due to invalid IL or missing references)
		//IL_042b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0430: Unknown result type (might be due to invalid IL or missing references)
		//IL_0434: Unknown result type (might be due to invalid IL or missing references)
		//IL_043b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0442: Unknown result type (might be due to invalid IL or missing references)
		//IL_0449: Unknown result type (might be due to invalid IL or missing references)
		//IL_044e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0450: Unknown result type (might be due to invalid IL or missing references)
		//IL_0452: Unknown result type (might be due to invalid IL or missing references)
		//IL_0457: Unknown result type (might be due to invalid IL or missing references)
		//IL_045b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0462: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_0470: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		//IL_048b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0496: Unknown result type (might be due to invalid IL or missing references)
		//IL_049b: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_050c: Unknown result type (might be due to invalid IL or missing references)
		//IL_051a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0528: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04de: Unknown result type (might be due to invalid IL or missing references)
		Bounds bounds = srcData[srcData.Length - 1].bounds;
		Vector3 min = bounds.min;
		Vector3 size = bounds.size;
		_ = PathList.Width / bounds.size.x;
		float randomScale = PathList.RandomScale;
		float meshOffset = PathList.MeshOffset;
		float baseRadius = PathList.Width * 0.5f;
		for (int i = 0; i < srcData.Length; i++)
		{
			if ((Object)(object)outputMeshes[i] == (Object)null)
			{
				continue;
			}
			MeshCache.Data data = srcData[i];
			MeshData val = dstData[i][0];
			int num = data.vertices.Length;
			int num2 = data.triangles.Length;
			int num3 = segmentCount * num;
			int num4 = segmentCount * num2;
			IndexFormat val2 = (IndexFormat)(num3 > 65535);
			val.SetVertexBufferParams(num3, new VertexAttributeDescriptor[4]
			{
				new VertexAttributeDescriptor((VertexAttribute)0, (VertexAttributeFormat)0, 3, 0),
				new VertexAttributeDescriptor((VertexAttribute)1, (VertexAttributeFormat)0, 3, 1),
				new VertexAttributeDescriptor((VertexAttribute)2, (VertexAttributeFormat)0, 4, 2),
				new VertexAttributeDescriptor((VertexAttribute)4, (VertexAttributeFormat)0, 2, 3)
			});
			val.SetIndexBufferParams(num4, val2);
			NativeArray<Vector3> vertexData = val.GetVertexData<Vector3>(0);
			NativeArray<Vector3> vertexData2 = val.GetVertexData<Vector3>(1);
			NativeArray<Vector4> vertexData3 = val.GetVertexData<Vector4>(2);
			NativeArray<Vector2> vertexData4 = val.GetVertexData<Vector2>(3);
			NativeArray<ushort> val3 = default;
			NativeArray<uint> val4 = default;
			if ((int)val2 == 0)
			{
				val3 = val.GetIndexData<ushort>();
			}
			else
			{
				val4 = val.GetIndexData<uint>();
			}
			for (int j = 0; j < segmentCount; j++)
			{
				float num5 = (float)(stepIndex + j) * stepSize;
				int num6 = j * num;
				int num7 = j * num2;
				for (int k = 0; k < num; k++)
				{
					Vector2 val5 = data.uv[k];
					Vector3 val6 = data.vertices[k];
					Vector3 val7 = data.normals[k];
					Vector4 val8 = data.tangents[k];
					float num8 = (pivotAligned ? (0.5f + val6.x / PathList.Width) : ((val6.x - min.x) / size.x));
					float num9 = (pivotAligned ? val6.y : (val6.y - min.y));
					if (topAligned)
					{
						num9 -= size.y;
					}
					float num10 = (val6.z - min.z) / size.z;
					float num11 = num5 + num10 * stepSize;
					Vector3 val9 = (PathList.Spline ? PathList.Path.GetPointCubicHermite(num11) : PathList.Path.GetPoint(num11));
					Vector3 tangent = PathList.Path.GetTangent(num11);
					Vector3 val10 = Vector3Ex.XZ3D(tangent);
					Vector3 normalized = val10.normalized;
					Vector3 val11 = rot90 * normalized;
					Vector3 val12 = Vector3.Cross(tangent, val11);
					Quaternion val13 = Quaternion.LookRotation(normalized, val12);
					float radius = PathList.GetRadius(num11, PathList.Path.Length, baseRadius, randomScale, scaleWidthWithLength);
					Vector3 val14 = val9 - val11 * radius;
					Vector3 val15 = val9 + val11 * radius;
					if (snapToTerrain)
					{
						val14.y = heightmap.GetHeight(val14);
						val15.y = heightmap.GetHeight(val15);
					}
					val14 += val12 * meshOffset;
					val15 += val12 * meshOffset;
					val6 = (pivotAligned ? Vector3.LerpUnclamped(val14, val15, num8) : Vector3.Lerp(val14, val15, num8));
					if ((snapStartToTerrain && num11 < 0.1f) || (snapEndToTerrain && num11 > PathList.Path.Length - 0.1f))
					{
						val6.y = heightmap.GetHeight(val6);
					}
					else
					{
						val6.y += num9;
					}
					val6 -= origin;
					val7 = val13 * val7;
					Vector3 val16 = new Vector3(val8.x, val8.y, val8.z);
					val16 = val13 * val16;
					val8.Set(val16.x, val16.y, val16.z, val8.w);
					if (normalSmoothing > 0f)
					{
						val7 = Vector3.Slerp(val7, Vector3.up, normalSmoothing);
					}
					if (roundVertices > 0)
					{
						val6.x = (float)Math.Round(val6.x, roundVertices);
						val6.y = (float)Math.Round(val6.y, roundVertices);
						val6.z = (float)Math.Round(val6.z, roundVertices);
					}
					vertexData[num6 + k] = val6;
					vertexData2[num6 + k] = val7;
					vertexData3[num6 + k] = val8;
					vertexData4[num6 + k] = val5;
				}
				if ((int)val2 == 0)
				{
					for (int l = 0; l < num2; l++)
					{
						val3[num7 + l] = (ushort)(num6 + data.triangles[l]);
					}
				}
				else
				{
					for (int m = 0; m < num2; m++)
					{
						val4[num7 + m] = (uint)(num6 + data.triangles[m]);
					}
				}
			}
			val.subMeshCount = 1;
			val.SetSubMesh(0, new SubMeshDescriptor(0, num4, (MeshTopology)0), (MeshUpdateFlags)0);
		}
	}

	static PathMeshTemplate()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
	}
}
