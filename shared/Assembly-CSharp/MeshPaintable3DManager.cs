using Unity.Mathematics;
using UnityEngine;

public class MeshPaintable3DManager : MonoBehaviour
{
	public struct UvTexel
	{
		private const float Scale = 1f / 65535f;

		public ushort u;

		public ushort v;

		public ushort objectId;

		public ushort facing;

		public bool IsEmpty
		{
			get
			{
				if (u == 0)
				{
					return v == 0;
				}
				return false;
			}
		}

		public float Facing => (float)(int)facing * (1f / 65535f);

		public float3 Value
		{
			get
			{
				//IL_0015: Unknown result type (might be due to invalid IL or missing references)
				//IL_001f: Unknown result type (might be due to invalid IL or missing references)
				return new float3((float)(int)u, (float)(int)v, (float)(int)objectId) * (1f / 65535f);
			}
		}
	}

	public Camera cameraPreview;

	public Camera camera3D;

	public int objectCount;
}
