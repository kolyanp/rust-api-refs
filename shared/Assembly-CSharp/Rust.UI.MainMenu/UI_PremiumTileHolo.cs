using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_PremiumTileHolo : BaseMeshEffect, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	[SerializeField]
	private bool hoverColours = true;

	[SerializeField]
	private bool liftOnHover = true;

	[Tooltip("Faded in with the selection, for cards whose content covers the border the shader turns green")]
	[SerializeField]
	private UIBorder selectedBorder;

	private bool isHovered;

	private float hover;

	private Vector2 lean;

	private Vector2 leanVelocity;

	private float selection;

	private Transform lifted;

	private float liftAmount;

	private float liftRestY;

	private float appliedLift;

	public bool IsSelected { get; set; }

	protected override void Awake()
	{
		((UIBehaviour)this).Awake();
		UI_StoreItemTile componentInParent = ((Component)this).GetComponentInParent<UI_StoreItemTile>();
		lifted = (((Object)(object)componentInParent != (Object)null && (Object)(object)componentInParent.animatedParent != (Object)null) ? ((Component)componentInParent.animatedParent).transform : ((Component)this).transform);
	}

	protected override void OnDisable()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		((BaseMeshEffect)this).OnDisable();
		isHovered = false;
		hover = 0f;
		lean = Vector2.zero;
		leanVelocity = Vector2.zero;
	}

	private void Update()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		if (liftOnHover)
		{
			UpdateLift();
		}
		bool num = isHovered && hoverColours;
		Vector2 zero = Vector2.zero;
		Pointer current = Pointer.current;
		if (num && current != null)
		{
			RectTransform rectTransform = ((BaseMeshEffect)this).graphic.rectTransform;
			Canvas rootCanvas = ((BaseMeshEffect)this).graphic.canvas.rootCanvas;
			Camera val = (((int)rootCanvas.renderMode == 0) ? null : rootCanvas.worldCamera);
			Vector2 val2 = default;
			RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, ((InputControl<Vector2>)(object)current.position).ReadValue(), val, ref val2);
			Rect rect = rectTransform.rect;
			zero.x = Mathf.Clamp((val2.x - rect.center.x) / (rect.width * 0.5f), -1f, 1f);
			zero.y = Mathf.Clamp((val2.y - rect.center.y) / (rect.height * 0.5f), -1f, 1f);
		}
		float num2 = (num ? 1f : 0f);
		float num3 = (IsSelected ? 1f : 0f);
		if (Mathf.Approximately(hover, num2) && Mathf.Approximately(selection, num3))
		{
			Vector2 val3 = lean - zero;
			if (val3.sqrMagnitude < 1E-05f && leanVelocity.sqrMagnitude < 0.0001f)
			{
				return;
			}
		}
		hover = Mathf.MoveTowards(hover, num2, Time.deltaTime / 0.25f);
		selection = Mathf.MoveTowards(selection, num3, Time.deltaTime / 0.15f);
		if ((Object)(object)selectedBorder != (Object)null)
		{
			Color color = selectedBorder.Color;
			color.a = selection;
			selectedBorder.Color = color;
		}
		SpringUtil.SimpleDampedSpring(ref lean.x, ref leanVelocity.x, zero.x, 0.44f, 14.8f, Time.deltaTime);
		SpringUtil.SimpleDampedSpring(ref lean.y, ref leanVelocity.y, zero.y, 0.44f, 14.8f, Time.deltaTime);
		((BaseMeshEffect)this).graphic.SetVerticesDirty();
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		isHovered = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		isHovered = false;
	}

	private void UpdateLift()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		Vector3 localPosition = lifted.localPosition;
		bool flag = Mathf.Approximately(localPosition.y, liftRestY + appliedLift);
		float num = (isHovered ? 1f : 0f);
		if (!flag || !Mathf.Approximately(liftAmount, num))
		{
			if (!flag)
			{
				liftRestY = localPosition.y;
				liftAmount = 0f;
			}
			liftAmount = Mathf.MoveTowards(liftAmount, num, Time.deltaTime / 0.15f);
			appliedLift = LeanTween.easeOutQuad(0f, 8.5f, liftAmount);
			localPosition.y = liftRestY + appliedLift;
			lifted.localPosition = localPosition;
		}
	}

	public override void ModifyMesh(VertexHelper vh)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		if (((UIBehaviour)this).IsActive())
		{
			Canvas canvas = ((BaseMeshEffect)this).graphic.canvas;
			if ((Object)(object)canvas != (Object)null)
			{
				canvas.additionalShaderChannels = (AdditionalCanvasShaderChannels)(canvas.additionalShaderChannels | 1);
			}
			Vector4 uv = new Vector4(lean.x, lean.y, hover, selection);
			UIVertex val = default;
			for (int i = 0; i < vh.currentVertCount; i++)
			{
				vh.PopulateUIVertex(ref val, i);
				val.uv1 = uv;
				vh.SetUIVertex(val, i);
			}
		}
	}
}
