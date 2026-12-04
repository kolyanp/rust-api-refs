using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_SoftEdges : BaseMeshEffect
{
	[Tooltip("Per side in the graphic's units: left, bottom, right, top")]
	[SerializeField]
	private Vector4 fade = new Vector4(120f, 100f, 120f, 80f);

	[Tooltip("Cut before the fade, in the same order")]
	[SerializeField]
	private Vector4 crop;

	private static readonly UIVertex[] corners = new UIVertex[4];

	private static readonly float[] columns = new float[4];

	private static readonly float[] rows = new float[4];

	private bool isCropped = true;

	public bool IsCropped
	{
		set
		{
			isCropped = value;
			((BaseMeshEffect)this).graphic.SetVerticesDirty();
		}
	}

	public override void ModifyMesh(VertexHelper vertexHelper)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0192: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0217: Unknown result type (might be due to invalid IL or missing references)
		//IL_021e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_023a: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_0329: Unknown result type (might be due to invalid IL or missing references)
		//IL_032d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0334: Unknown result type (might be due to invalid IL or missing references)
		//IL_033b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0343: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_0367: Unknown result type (might be due to invalid IL or missing references)
		//IL_0376: Unknown result type (might be due to invalid IL or missing references)
		//IL_0385: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0390: Unknown result type (might be due to invalid IL or missing references)
		//IL_0397: Unknown result type (might be due to invalid IL or missing references)
		//IL_039e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_03dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0413: Unknown result type (might be due to invalid IL or missing references)
		//IL_040f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0415: Unknown result type (might be due to invalid IL or missing references)
		//IL_041b: Unknown result type (might be due to invalid IL or missing references)
		if (!((UIBehaviour)this).IsActive() || vertexHelper.currentVertCount != 4)
		{
			return;
		}
		int num = 0;
		int num2 = 0;
		for (int i = 0; i < corners.Length; i++)
		{
			vertexHelper.PopulateUIVertex(ref corners[i], i);
			Vector3 position = corners[i].position;
			if (position.x + position.y < corners[num].position.x + corners[num].position.y)
			{
				num = i;
			}
			if (position.x + position.y > corners[num2].position.x + corners[num2].position.y)
			{
				num2 = i;
			}
		}
		Vector3 position2 = corners[num].position;
		Vector3 position3 = corners[num2].position;
		Vector4 uv = corners[num].uv0;
		Vector4 uv2 = corners[num2].uv0;
		if (position3.x <= position2.x || position3.y <= position2.y)
		{
			return;
		}
		Vector2 val = new Vector2((uv2.x - uv.x) / (position3.x - position2.x), (uv2.y - uv.y) / (position3.y - position2.y));
		Vector4 val2 = (isCropped ? crop : Vector4.zero);
		position2 += new Vector3(val2.x, val2.y, 0f);
		position3 -= new Vector3(val2.z, val2.w, 0f);
		uv += new Vector4(val2.x * val.x, val2.y * val.y, 0f, 0f);
		uv2 -= new Vector4(val2.z * val.x, val2.w * val.y, 0f, 0f);
		float num3 = position3.x - position2.x;
		float num4 = position3.y - position2.y;
		if (num3 <= 0f || num4 <= 0f)
		{
			return;
		}
		columns[0] = 0f;
		columns[1] = Mathf.Min(fade.x, num3 * 0.5f);
		columns[2] = num3 - Mathf.Min(fade.z, num3 * 0.5f);
		columns[3] = num3;
		rows[0] = 0f;
		rows[1] = Mathf.Min(fade.y, num4 * 0.5f);
		rows[2] = num4 - Mathf.Min(fade.w, num4 * 0.5f);
		rows[3] = num4;
		Color32 color = corners[num].color;
		Color32 val3 = new Color32(color.r, color.g, color.b, (byte)0);
		vertexHelper.Clear();
		for (int j = 0; j < rows.Length; j++)
		{
			for (int k = 0; k < columns.Length; k++)
			{
				UIVertex simpleVert = UIVertex.simpleVert;
				simpleVert.position = new Vector3(position2.x + columns[k], position2.y + rows[j], position2.z);
				simpleVert.uv0 = Vector4.op_Implicit(new Vector2(Mathf.Lerp(uv.x, uv2.x, columns[k] / num3), Mathf.Lerp(uv.y, uv2.y, rows[j] / num4)));
				bool flag = j == 0 || j == rows.Length - 1 || k == 0 || k == columns.Length - 1;
				simpleVert.color = (flag ? val3 : color);
				vertexHelper.AddVert(simpleVert);
			}
		}
		for (int l = 0; l < rows.Length - 1; l++)
		{
			for (int m = 0; m < columns.Length - 1; m++)
			{
				int num5 = l * columns.Length + m;
				vertexHelper.AddTriangle(num5, num5 + columns.Length, num5 + columns.Length + 1);
				vertexHelper.AddTriangle(num5 + columns.Length + 1, num5 + 1, num5);
			}
		}
	}

	public UI_SoftEdges()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
	}
}
