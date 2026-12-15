
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class OrderBubble : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CustomerOrder customerOrder;
    [SerializeField] private CustomerMovement customerMovement;

    [SerializeField] private Image orderIcon;
    [SerializeField] private Image secondOrderIcon;

    [SerializeField] private GameObject orderBubbleCanvas;

    [Header("Product Sprites")]
    [SerializeField] private Sprite croissantSprite;
    [SerializeField] private Sprite matchaSprite;

    [Header("Display Settings")]
    [SerializeField] private float showDelay = 0.5f;

    [Header("Icon Position")]
    [SerializeField] private float singleIconX = 0f;
    [SerializeField] private float firstIconX = -20f;
    [SerializeField] private float secondIconX = 20f;

    private Coroutine showRoutine;

    private void Awake()
    {
        if (customerOrder == null)
            customerOrder = GetComponent<CustomerOrder>();

        if (customerMovement == null)
            customerMovement = GetComponent<CustomerMovement>();

        if (orderBubbleCanvas != null)
            orderBubbleCanvas.SetActive(false);

        if (orderIcon != null)
            orderIcon.gameObject.SetActive(false);

        if (secondOrderIcon != null)
            secondOrderIcon.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (showRoutine != null)
            StopCoroutine(showRoutine);

        showRoutine = StartCoroutine(ShowBubbleRoutine());
    }

    private Sprite GetProductSprite(ProductType product)
    {
        switch (product)
        {
            case ProductType.Croissant:
                return croissantSprite;

            case ProductType.Matcha:
                return matchaSprite;

            default:
                return null;
        }
    }

    private void UpdateOrderIcon()
    {
        if (customerOrder == null || orderIcon == null)
            return;

        var products = customerOrder.OrderedProducts;

        // Sembunyikan ikon sebelumnya
        orderIcon.gameObject.SetActive(false);

        if (secondOrderIcon != null)
            secondOrderIcon.gameObject.SetActive(false);

        if (products == null || products.Count == 0)
            return;

        // Ambil posisi Y awal masing-masing ikon
        RectTransform firstRect = orderIcon.rectTransform;

        float firstY = firstRect.anchoredPosition.y;

        // =================================
        // PESANAN PERTAMA
        // =================================

        orderIcon.sprite = GetProductSprite(products[0]);
        orderIcon.preserveAspect = true;

        if (products.Count == 1)
        {
            // Satu produk berada di tengah
            firstRect.anchoredPosition = new Vector2(
                singleIconX,
                firstY
            );

            orderIcon.gameObject.SetActive(
                orderIcon.sprite != null
            );

            return;
        }

        // =================================
        // PESANAN DUA PRODUK
        // =================================

        if (secondOrderIcon == null)
        {
            Debug.LogWarning(
                "OrderBubble: Second Order Icon belum dipasang!",
                this
            );

            orderIcon.gameObject.SetActive(
                orderIcon.sprite != null
            );

            return;
        }

        RectTransform secondRect = secondOrderIcon.rectTransform;

        float secondY = secondRect.anchoredPosition.y;

        // Ikon pertama di kiri
        firstRect.anchoredPosition = new Vector2(
            firstIconX,
            firstY
        );

        // Ikon kedua di kanan
        secondOrderIcon.sprite = GetProductSprite(products[1]);
        secondOrderIcon.preserveAspect = true;

        secondRect.anchoredPosition = new Vector2(
            secondIconX,
            secondY
        );

        orderIcon.gameObject.SetActive(
            orderIcon.sprite != null
        );

        secondOrderIcon.gameObject.SetActive(
            secondOrderIcon.sprite != null
        );
    }

    private IEnumerator ShowBubbleRoutine()
    {
        if (customerMovement == null || orderBubbleCanvas == null)
        {
            Debug.LogWarning(
                "OrderBubble: CustomerMovement atau Bubble Canvas belum dipasang!",
                this
            );

            showRoutine = null;
            yield break;
        }

        // Tunggu NPC sampai di posisi antrean
        while (customerMovement.IsMoving)
            yield return null;

        // Tunggu satu frame untuk memastikan order sudah dibuat
        yield return null;

        // Perbarui ikon pesanan
        UpdateOrderIcon();

        // Delay sebelum bubble muncul
        if (showDelay > 0f)
            yield return new WaitForSeconds(showDelay);

        orderBubbleCanvas.SetActive(true);

        showRoutine = null;
    }

    public void HideBubble()
    {
        if (showRoutine != null)
        {
            StopCoroutine(showRoutine);
            showRoutine = null;
        }

        if (orderBubbleCanvas != null)
            orderBubbleCanvas.SetActive(false);
    }
}
