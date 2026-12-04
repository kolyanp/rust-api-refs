using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Facepunch.MarchingCubes;

[BurstCompile(/*Could not decode attribute arguments.*/)]
internal struct WriteMeshDataJob : IJob
{
	[ReadOnly]
	public NativeArray<MarchVertex> vertices;

	[ReadOnly]
	public NativeArray<int> indices;

	public MeshData meshData;

	public bool withNormals;

	public bool withCurvature;

	private const int CurvatureSmoothingPasses = 2;

	public void Execute()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		int length = vertices.Length;
		int length2 = indices.Length;
		NativeArray<VertexAttributeDescriptor> val = new NativeArray<VertexAttributeDescriptor>(withCurvature ? 3 : ((!withNormals) ? 1 : 2), (Allocator)2, (NativeArrayOptions)1);
		val[0] = new VertexAttributeDescriptor((VertexAttribute)0, (VertexAttributeFormat)0, 3, 0);
		if (withNormals)
		{
			val[1] = new VertexAttributeDescriptor((VertexAttribute)1, (VertexAttributeFormat)0, 3, 1);
		}
		if (withCurvature)
		{
			val[2] = new VertexAttributeDescriptor((VertexAttribute)7, (VertexAttributeFormat)0, 1, 2);
		}
		meshData.SetVertexBufferParams(length, val);
		NativeArray<float3> vertexData = meshData.GetVertexData<float3>(0);
		for (int i = 0; i < length; i++)
		{
			vertexData[i] = vertices[i].position;
		}
		bool flag = length <= 65535;
		meshData.SetIndexBufferParams(length2, (IndexFormat)(!flag));
		if (flag)
		{
			NativeArray<ushort> indexData = meshData.GetIndexData<ushort>();
			for (int j = 0; j < length2; j++)
			{
				indexData[j] = (ushort)indices[j];
			}
		}
		else
		{
			meshData.GetIndexData<int>().CopyFrom(indices);
		}
		if (withNormals)
		{
			WriteNormals();
		}
		if (withCurvature)
		{
			WriteCurvature();
		}
		meshData.subMeshCount = 1;
		meshData.SetSubMesh(0, new SubMeshDescriptor(0, length2, (MeshTopology)0), (MeshUpdateFlags)13);
	}

	private void WriteCurvature()
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		int length = vertices.Length;
		NativeArray<float> vertexData = meshData.GetVertexData<float>(2);
		for (int i = 0; i < length; i++)
		{
			vertexData[i] = vertices[i].curvature;
		}
		NativeArray<int> val = new NativeArray<int>(length, (Allocator)2, (NativeArrayOptions)0);
		for (int j = 0; j < length; j++)
		{
			val[j] = 1;
		}
		for (int k = 0; k < indices.Length; k++)
		{
			int num = indices[k];
			val[num] += 2;
		}
		NativeArray<float> val2 = new NativeArray<float>(length, (Allocator)2, (NativeArrayOptions)0);
		for (int l = 0; l < 2; l++)
		{
			val2.CopyFrom(vertexData);
			for (int m = 0; m < indices.Length; m += 3)
			{
				int num2 = indices[m];
				int num3 = indices[m + 1];
				int num4 = indices[m + 2];
				ref NativeArray<float> reference = ref val2;
				int num = num2;
				reference[num] += vertexData[num3] + vertexData[num4];
				reference = ref val2;
				num = num3;
				reference[num] += vertexData[num2] + vertexData[num4];
				reference = ref val2;
				num = num4;
				reference[num] += vertexData[num2] + vertexData[num3];
			}
			for (int n = 0; n < length; n++)
			{
				vertexData[n] = val2[n] / (float)val[n];
			}
		}
	}

	private void WriteNormals()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		NativeArray<float3> array = meshData.GetVertexData<float3>(1);
		array.MemClear<float3>();
		for (int i = 0; i < indices.Length; i += 3)
		{
			int num = indices[i];
			int num2 = indices[i + 1];
			int num3 = indices[i + 2];
			float3 position = vertices[num].position;
			float3 val = math.cross(vertices[num2].position - position, vertices[num3].position - position);
			ref NativeArray<float3> reference = ref array;
			int num4 = num;
			reference[num4] += val;
			reference = ref array;
			num4 = num2;
			reference[num4] += val;
			reference = ref array;
			num4 = num3;
			reference[num4] += val;
		}
		for (int j = 0; j < array.Length; j++)
		{
			float3 normal = vertices[j].normal;
			float3 val2 = array[j];
			array[j] = ((math.lengthsq(normal) > 1E-12f && math.dot(normal, val2) > 0f) ? math.normalize(normal) : math.normalizesafe(val2, default(float3)));
		}
	}
}
