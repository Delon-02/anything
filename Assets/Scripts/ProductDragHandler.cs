using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(CanvasGroup))]
public class ProductDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [SerializeField] private ProductType productType;
    private CanvasGroup canvasGroup;
    private Transform originalParent;
    private Vector3 originalPosition;
    private Canvas rootCanvas;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null) rootCanvas = parentCanvas.rootCanvas;
        else Debug.LogError("ProductDragHandler: Objek harus berada di dalam Canvas.", this);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (rootCanvas == null) return;
        originalParent = transform.parent;
        originalPosition = transform.position;
        transform.SetParent(rootCanvas.transform, true);
        transform.SetAsLastSibling();
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (rootCanvas != null) transform.position = eventData.position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (originalParent != null) transform.SetParent(originalParent, true);
        transform.position = originalPosition;
        canvasGroup.blocksRaycasts = true;
    }

    public ProductType GetProductType() => productType;
}
