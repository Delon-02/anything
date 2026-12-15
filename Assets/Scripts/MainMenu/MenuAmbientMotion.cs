using UnityEngine;

public class MenuAmbientMotion : MonoBehaviour
{
    [SerializeField] private Vector2 movement = new Vector2(0f, 5f);
    [SerializeField] private float speed = 0.45f;
    private RectTransform rect;
    private Vector2 start;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        start = rect.anchoredPosition;
    }

    private void Update()
    {
        float wave = Mathf.Sin(Time.unscaledTime * speed);
        rect.anchoredPosition = start + movement * wave;
    }
}
