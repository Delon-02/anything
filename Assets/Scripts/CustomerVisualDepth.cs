
using UnityEngine;

public class CustomerVisualDepth : MonoBehaviour
{
    [Header("Perspective Settings")]
    [SerializeField] private float farY = 2.5f;
    [SerializeField] private float nearY = -1.5f;

    [SerializeField] private float minScale = 0.45f;
    [SerializeField] private float maxScale = 1f;

    [Header("Sorting Settings")]
    [SerializeField] private int baseSortingOrder = 0;
    [SerializeField] private int sortingRange = 100;

    [Header("Smoothing")]
    [SerializeField] private bool smoothScale = true;
    [SerializeField] private float scaleSpeed = 8f;

    private SpriteRenderer[] spriteRenderers;

    private Vector3 originalScale;
    private Vector3 targetScale;

    private int[] originalSortingOrders;

    private void Awake()
    {
        originalScale = transform.localScale;

        spriteRenderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        originalSortingOrders =
            new int[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            originalSortingOrders[i] =
                spriteRenderers[i].sortingOrder;
        }
    }

    private void LateUpdate()
    {
        UpdatePerspective();
    }

    private void UpdatePerspective()
    {
        float depth = Mathf.InverseLerp(
            farY,
            nearY,
            transform.position.y
        );

        depth = Mathf.Clamp01(depth);

        float currentScale = Mathf.Lerp(
            minScale,
            maxScale,
            depth
        );

        targetScale = originalScale * currentScale;

        if (smoothScale)
        {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                targetScale,
                Time.deltaTime * scaleSpeed
            );
        }
        else
        {
            transform.localScale = targetScale;
        }

        int depthOrder = Mathf.RoundToInt(
            depth * sortingRange
        );

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            if (spriteRenderers[i] == null)
                continue;

            spriteRenderers[i].sortingOrder =
                baseSortingOrder +
                originalSortingOrders[i] +
                depthOrder;
        }
    }

    public void SetDepthRange(float far, float near)
    {
        farY = far;
        nearY = near;
    }
}
