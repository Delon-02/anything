using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class MenuPointerController : MonoBehaviour
{
    [SerializeField] private RectTransform pointer;
    [SerializeField] private Canvas canvas;
    [SerializeField] private Vector2 offset = new Vector2(-34f, 0f);
    private RectTransform selected;

    private void Awake()
    {
        if (pointer != null) pointer.gameObject.SetActive(false);
    }

    public void Show(RectTransform target)
    {
        if (pointer == null || target == null || canvas == null) return;
        RectTransform canvasRect = canvas.transform as RectTransform;
        Vector3 world = target.TransformPoint(new Vector3(-target.rect.width * 0.5f, 0f, 0f));
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, world);
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screen,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera,
            out local);
        pointer.SetParent(canvasRect, false);
        pointer.anchoredPosition = local + offset;
        pointer.gameObject.SetActive(true);
        pointer.SetAsLastSibling();
    }

    public void HoverExit(RectTransform target)
    {
        if (selected != null) Show(selected);
        else if (pointer != null) pointer.gameObject.SetActive(false);
    }

    public void Select(RectTransform target)
    {
        selected = target;
        Show(target);
    }
}
