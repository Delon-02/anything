
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ServingTray : MonoBehaviour, IDropHandler
{
    [Header("References")]
    [SerializeField] private SellingMinigameManager minigameManager;

    [Header("Product Slots")]
    [SerializeField] private Image placedProductIcon;
    [SerializeField] private Image placedProductIcon2;

    private readonly List<ProductType> placedProducts =
        new List<ProductType>();

    private void Awake()
    {
        ClearTray();
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag == null ||
            minigameManager == null)
            return;

        ProductDragHandler draggedProduct =
            eventData.pointerDrag.GetComponent<ProductDragHandler>();

        if (draggedProduct == null)
            return;

        ProductType product = draggedProduct.GetProductType();

        if (!minigameManager.CanSelectProduct(product))
            return;

        Image productImage =
            eventData.pointerDrag.GetComponent<Image>();

        if (productImage == null)
            return;

        Image targetSlot = placedProductIcon;

        if (placedProducts.Count == 1)
            targetSlot = placedProductIcon2;

        if (targetSlot == null)
            return;

        targetSlot.sprite = productImage.sprite;
        targetSlot.preserveAspect = true;
        targetSlot.color = Color.white;
        targetSlot.raycastTarget = false;
        targetSlot.gameObject.SetActive(true);

        placedProducts.Add(product);

        minigameManager.TrySelectProduct(product);

        Debug.Log("Produk masuk tray: " + product);
    }

    public void ClearTray()
    {
        placedProducts.Clear();

        ClearSlot(placedProductIcon);
        ClearSlot(placedProductIcon2);
    }

    private void ClearSlot(Image slot)
    {
        if (slot == null)
            return;

        slot.sprite = null;
        slot.gameObject.SetActive(false);
        slot.raycastTarget = false;
    }
}
