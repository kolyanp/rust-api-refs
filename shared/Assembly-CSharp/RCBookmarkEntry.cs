using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RCBookmarkEntry : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
{
	private ComputerMenu owner;

	public RectTransform connectButton;

	public RectTransform disconnectButton;

	public GameObject deleteButton;

	public GameObject moveUpButton;

	public GameObject moveDownButton;

	public GameObject dropAboveIndicator;

	public GameObject dropBelowIndicator;

	public RawImage onlineIndicator;

	public RawImage offlineIndicator;

	public GameObject selectedindicator;

	public Image backgroundImage;

	public Color selectedColor;

	public Color activeColor;

	public Color inactiveColor;

	public Text nameLabel;

	public EventTrigger eventTrigger;

	public string identifier { get; private set; }

	public bool isSelected { get; private set; }

	public bool isControlling { get; private set; }

	public void OnPointerEnter(PointerEventData eventData)
	{
	}

	public void OnPointerExit(PointerEventData eventData)
	{
	}

	public void OnBeginDrag(PointerEventData eventData)
	{
	}

	public void OnDrag(PointerEventData eventData)
	{
	}

	public void OnEndDrag(PointerEventData eventData)
	{
	}
}
