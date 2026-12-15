using UnityEngine;
using UnityEngine.EventSystems;

public class MenuPointerTarget : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, ISelectHandler
{
    [SerializeField] private MenuPointerController pointerController;
    private RectTransform rect;

    private void Awake() { rect = transform as RectTransform; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (pointerController != null) pointerController.Show(rect);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (pointerController != null) pointerController.HoverExit(rect);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pointerController != null) pointerController.Select(rect);
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (pointerController != null) pointerController.Show(rect);
    }
}
