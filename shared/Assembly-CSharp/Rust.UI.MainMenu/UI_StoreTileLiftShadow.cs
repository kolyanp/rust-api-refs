using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Rust.UI.MainMenu;

public class UI_StoreTileLiftShadow : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	private static readonly int ShadowRectId = Shader.PropertyToID("_StoreTileShadowRect");

	private static readonly int ShadowId = Shader.PropertyToID("_StoreTileShadow");

	private static UI_StoreTileLiftShadow caster;

	[SerializeField]
	private float liftedStrength = 0.35f;

	[SerializeField]
	private float softness = 34f;

	[SerializeField]
	private float drop = 14f;

	[SerializeField]
	private float spread = -10f;

	[SerializeField]
	private float duration = 0.15f;

	private readonly Vector3[] corners = new Vector3[4];

	private RectTransform card;

	private bool isHovered;

	private float lift;

	[RuntimeInitializeOnLoadMethod(/*Could not decode attribute arguments.*/)]
	private static void ClearShadow()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		Shader.SetGlobalVector(ShadowId, Vector4.zero);
		caster = null;
	}

	private void OnEnable()
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected Obj, but got Unknown
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		UI_StoreItemTile component = ((Component)this).GetComponent<UI_StoreItemTile>();
		card = (((Object)(object)component != (Object)null && (Object)(object)component.animatedParent != (Object)null) ? ((RectTransform)((Component)component.animatedParent).transform) : ((RectTransform)((Component)this).transform));
		UI_PremiumTileHolo componentInChildren = ((Component)this).GetComponentInChildren<UI_PremiumTileHolo>(true);
		if ((Object)(object)componentInChildren != (Object)null)
		{
			((Component)componentInChildren).GetComponent<Graphic>().SetVerticesDirty();
		}
	}

	private void OnDisable()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		isHovered = false;
		lift = 0f;
		if ((Object)(object)caster == (Object)(object)this)
		{
			Shader.SetGlobalVector(ShadowId, Vector4.zero);
			caster = null;
		}
	}

	private void Update()
	{
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		if (!isHovered && lift <= 0f)
		{
			return;
		}
		float num = (isHovered ? 1f : 0f);
		lift = Mathf.MoveTowards(lift, num, Time.deltaTime / duration);
		if ((Object)(object)caster != (Object)(object)this && isHovered && ((Object)(object)caster == (Object)null || lift >= caster.lift))
		{
			caster = this;
		}
		if (!((Object)(object)caster != (Object)(object)this))
		{
			Transform transform = ((Component)((Component)this).GetComponentInChildren<Graphic>().canvas.rootCanvas).transform;
			((RectTransform)((Component)this).transform).GetWorldCorners(corners);
			float y = transform.InverseTransformPoint(corners[0]).y;
			card.GetWorldCorners(corners);
			Vector3 val = transform.InverseTransformPoint(corners[0]);
			Vector3 val2 = transform.InverseTransformPoint(corners[2]);
			float num2 = val.y - y;
			Shader.SetGlobalVector(ShadowRectId, new Vector4(val.x, val.y, val2.x, val2.y));
			Shader.SetGlobalVector(ShadowId, new Vector4(liftedStrength * LeanTween.easeOutQuad(0f, 1f, lift), softness, drop + num2, spread));
			if (lift <= 0f && !isHovered)
			{
				Shader.SetGlobalVector(ShadowId, Vector4.zero);
				caster = null;
			}
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		isHovered = true;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		isHovered = false;
	}
}
