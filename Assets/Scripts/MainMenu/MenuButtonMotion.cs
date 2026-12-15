using UnityEngine;
using UnityEngine.EventSystems;

public class MenuButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] private float hoverScale = 1.035f;
    [SerializeField] private float pressedScale = 0.97f;
    [SerializeField] private float smooth = 14f;
    private Vector3 normal;
    private Vector3 target;

    private void Awake() { normal = transform.localScale; target = normal; }

    private void Update()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * smooth);
    }

    public void OnPointerEnter(PointerEventData e) { target = normal * hoverScale; }
    public void OnPointerExit(PointerEventData e) { target = normal; }
    public void OnPointerDown(PointerEventData e) { target = normal * pressedScale; }
    public void OnPointerUp(PointerEventData e) { target = normal * hoverScale; }
}
