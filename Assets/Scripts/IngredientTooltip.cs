
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class IngredientTooltip : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerClickHandler
{
    [Header("Data Bahan")]
    [SerializeField] private IngredientType ingredient;

    [Header("Bubble")]
    [SerializeField] private GameObject tooltipPanel;
    [SerializeField] private TMP_Text ingredientNameText;
    [SerializeField] private TMP_Text totalAmountText;

    private bool isPinned;

    private void Awake()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.SetActive(false);

            // Agar bubble tidak menghalangi deteksi mouse pada icon.
            Graphic[] graphics =
                tooltipPanel.GetComponentsInChildren<Graphic>(true);

            foreach (Graphic graphic in graphics)
            {
                graphic.raycastTarget = false;
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isPinned)
        {
            HideTooltip();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        isPinned = !isPinned;

        if (isPinned)
        {
            ShowTooltip();
        }
        else
        {
            HideTooltip();
        }
    }

    private void ShowTooltip()
    {
        if (tooltipPanel == null)
            return;

        RefreshTooltip();
        tooltipPanel.SetActive(true);
    }

    private void HideTooltip()
    {
        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

    private void RefreshTooltip()
    {
        if (ingredientNameText != null)
            ingredientNameText.text = GetIngredientName();

        if (totalAmountText != null)
        {
            int total = 0;

            if (IngredientInventoryManager.Instance != null)
            {
                total = IngredientInventoryManager.Instance
                    .GetPlayerAmount(ingredient);
            }

            totalAmountText.text = "Jumlah: " + total;
        }
    }

    private string GetIngredientName()
    {
        switch (ingredient)
        {
            case IngredientType.Flour: return "Tepung";
            case IngredientType.Butter: return "Mentega";
            case IngredientType.Sugar: return "Gula";
            case IngredientType.Salt: return "Garam";
            case IngredientType.Yeast: return "Ragi";
            case IngredientType.Milk: return "Susu";
            case IngredientType.MatchaPowder: return "Bubuk Matcha";
            case IngredientType.Water: return "Air";
            default: return "Bahan";
        }
    }

    private void OnDisable()
    {
        isPinned = false;

        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }
}
