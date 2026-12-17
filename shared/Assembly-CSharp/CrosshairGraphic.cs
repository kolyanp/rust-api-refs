using UnityEngine;
using UnityEngine.UI;

public class CrosshairGraphic : MaskableGraphic
{
	private const int ExtentStep = 16;

	private static readonly int FillColorId = Shader.PropertyToID("_FillColor");

	private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

	private static readonly int ArmsId = Shader.PropertyToID("_Arms");

	private static readonly int LinesId = Shader.PropertyToID("_Lines");

	private static readonly int ShapeId = Shader.PropertyToID("_Shape");

	private static readonly int OutlineId = Shader.PropertyToID("_Outline");

	private static readonly int ArmFadeId = Shader.PropertyToID("_ArmFade");

	private static readonly int ShadowId = Shader.PropertyToID("_Shadow");

	private Material crosshairMaterial;

	private CrosshairShape shape;

	private bool pixelSnap = true;

	private float spread;

	private float animationScale = 1f;

	private bool propertiesDirty = true;

	private bool oddCentre;

	private int requiredExtent;

	private int builtExtent;

	private bool builtOddCentre;

	private float builtScreenHeight;

	private Vector3 builtPosition;

	private Vector3 builtScale;

	public override Material defaultMaterial
	{
		get
		{
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Expected Obj, but got Unknown
			if ((Object)(object)crosshairMaterial == (Object)null)
			{
				crosshairMaterial = new Material(Shader.Find("UI/Crosshair"))
				{
					hideFlags = (HideFlags)52
				};
			}
			return crosshairMaterial;
		}
	}

	public bool PixelSnap
	{
		get
		{
			return pixelSnap;
		}
		set
		{
			if (pixelSnap != value)
			{
				pixelSnap = value;
				propertiesDirty = true;
			}
		}
	}

	public float Spread
	{
		get
		{
			return spread;
		}
		set
		{
			if (spread != value)
			{
				spread = value;
				propertiesDirty = true;
			}
		}
	}

	public float AnimationScale
	{
		get
		{
			return animationScale;
		}
		set
		{
			if (animationScale != value)
			{
				animationScale = value;
				propertiesDirty = true;
			}
		}
	}

	public void SetShape(in CrosshairShape value)
	{
		if (!shape.Equals(value))
		{
			shape = value;
			propertiesDirty = true;
		}
	}

	protected override void OnEnable()
	{
		((MaskableGraphic)this).OnEnable();
		propertiesDirty = true;
		UpdateProperties();
	}

	protected override void OnDestroy()
	{
		((Graphic)this).OnDestroy();
		if (!((Object)(object)crosshairMaterial == (Object)null))
		{
			if (Application.isPlaying)
			{
				Object.Destroy((Object)(object)crosshairMaterial);
			}
			else
			{
				Object.DestroyImmediate((Object)(object)crosshairMaterial);
			}
		}
	}

	private void LateUpdate()
	{
		UpdateProperties();
	}

	private void UpdateProperties()
	{
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		float screenHeight = GetScreenHeight();
		if (screenHeight != builtScreenHeight)
		{
			propertiesDirty = true;
		}
		if (propertiesDirty)
		{
			propertiesDirty = false;
			ApplyMaterialProperties(screenHeight);
		}
		if (requiredExtent > builtExtent || oddCentre != builtOddCentre || screenHeight != builtScreenHeight || ((Component)this).transform.position != builtPosition || ((Component)this).transform.lossyScale != builtScale)
		{
			((Graphic)this).SetVerticesDirty();
		}
	}

	private void ApplyMaterialProperties(float screenHeight)
	{
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		CrosshairMetrics metrics = CrosshairLayout.Measure(in shape, screenHeight, spread, animationScale, pixelSnap);
		oddCentre = metrics.OddCentre;
		requiredExtent = Mathf.CeilToInt((metrics.Reach + 2f) / 16f) * 16;
		Vector4 arms = new Vector4((float)(shape.ArmRight ? 1 : 0), (float)(shape.ArmLeft ? 1 : 0), (float)(shape.ArmTop ? 1 : 0), (float)(shape.ArmBottom ? 1 : 0));
		Vector4 lines = new Vector4(metrics.Thickness, metrics.Length, metrics.Gap, 0f);
		Vector4 shapeFlags = new Vector4(metrics.Dot * 0.5f, (float)shape.DotShape, (float)(shape.Ring ? 1 : 0), (float)(shape.Rotate45 ? 1 : 0));
		Vector4 armFade = new Vector4(shape.ArmFade, shape.ArmFadeCurve, 0f, 0f);
		Vector4 shadow = new Vector4(metrics.ShadowOffset.x, metrics.ShadowOffset.y, metrics.ShadowSoftness, shape.ShadowOpacity);
		SetProperties(((Graphic)this).material);
		Material materialForRendering = ((Graphic)this).materialForRendering;
		if ((Object)(object)materialForRendering != (Object)(object)((Graphic)this).material)
		{
			SetProperties(materialForRendering);
		}
		void SetProperties(Material target)
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_007c: Unknown result type (might be due to invalid IL or missing references)
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			target.SetColor(FillColorId, shape.FillColor);
			target.SetColor(OutlineColorId, shape.OutlineColor);
			target.SetVector(ArmsId, arms);
			target.SetVector(LinesId, lines);
			target.SetVector(ShapeId, shapeFlags);
			target.SetFloat(OutlineId, metrics.Outline);
			target.SetVector(ArmFadeId, armFade);
			target.SetVector(ShadowId, shadow);
		}
	}

	private float GetScreenHeight()
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		Canvas val = (((Object)(object)((Graphic)this).canvas != (Object)null) ? ((Graphic)this).canvas.rootCanvas : null);
		if (!((Object)(object)val != (Object)null))
		{
			return Screen.height;
		}
		Rect pixelRect = val.pixelRect;
		return pixelRect.height;
	}

	protected override void OnPopulateMesh(VertexHelper vh)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0173: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0190: Unknown result type (might be due to invalid IL or missing references)
		//IL_0196: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0215: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0223: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		//IL_022d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0232: Unknown result type (might be due to invalid IL or missing references)
		//IL_0238: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_024a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0251: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_025e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0274: Unknown result type (might be due to invalid IL or missing references)
		vh.Clear();
		builtExtent = requiredExtent;
		builtOddCentre = oddCentre;
		builtScreenHeight = GetScreenHeight();
		builtPosition = ((Component)this).transform.position;
		builtScale = ((Component)this).transform.lossyScale;
		if (!((Object)(object)((Graphic)this).canvas == (Object)null) && builtExtent > 0)
		{
			Camera obj = (((int)((Graphic)this).canvas.renderMode == 0) ? null : ((Graphic)this).canvas.worldCamera);
			Rect rect = ((Graphic)this).rectTransform.rect;
			Vector2 center = rect.center;
			Vector2 val = RectTransformUtility.WorldToScreenPoint(obj, ((Transform)((Graphic)this).rectTransform).TransformPoint(Vector2.op_Implicit(center)));
			Vector2 val2 = RectTransformUtility.WorldToScreenPoint(obj, ((Transform)((Graphic)this).rectTransform).TransformPoint(Vector2.op_Implicit(center + Vector2.right)));
			Vector2 val3 = RectTransformUtility.WorldToScreenPoint(obj, ((Transform)((Graphic)this).rectTransform).TransformPoint(Vector2.op_Implicit(center + Vector2.up)));
			Vector2 val4 = new Vector2(val2.x - val.x, val3.y - val.y);
			if (!(Mathf.Abs(val4.x) < 0.0001f) && !(Mathf.Abs(val4.y) < 0.0001f))
			{
				Vector2 val5 = CrosshairLayout.SnapCentre(val, builtOddCentre);
				float num = (float)builtExtent + (builtOddCentre ? 0.5f : 0f);
				Vector2 val6 = center + (val5 - val) / val4;
				Vector2 val7 = new Vector2(num / val4.x, num / val4.y);
				Color32 val8 = Color32.op_Implicit(((Graphic)this).color);
				vh.AddVert(Vector2.op_Implicit(val6 + new Vector2(0f - val7.x, 0f - val7.y)), val8, Vector4.op_Implicit(new Vector2(0f - num, 0f - num)));
				vh.AddVert(Vector2.op_Implicit(val6 + new Vector2(0f - val7.x, val7.y)), val8, Vector4.op_Implicit(new Vector2(0f - num, num)));
				vh.AddVert(Vector2.op_Implicit(val6 + new Vector2(val7.x, val7.y)), val8, Vector4.op_Implicit(new Vector2(num, num)));
				vh.AddVert(Vector2.op_Implicit(val6 + new Vector2(val7.x, 0f - val7.y)), val8, Vector4.op_Implicit(new Vector2(num, 0f - num)));
				vh.AddTriangle(0, 1, 2);
				vh.AddTriangle(2, 3, 0);
			}
		}
	}
}
