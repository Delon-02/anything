
using UnityEngine;
using TMPro;

public class PlayerInventoryUI : MonoBehaviour
{
    [Header("Panel Inventaris")]
    [SerializeField] private GameObject inventoryPanel;

    [Header("Jumlah Bahan")]
    [SerializeField] private TMP_Text[] ingredientAmountTexts;

    private void Start()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);

        RefreshUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
        {
            ToggleInventory();
        }
    }

    public void ToggleInventory()
    {
        if (inventoryPanel == null)
        {
            Debug.LogError("Inventory Panel belum dipasang!");
            return;
        }

        bool newState = !inventoryPanel.activeSelf;
        inventoryPanel.SetActive(newState);

        if (newState)
            RefreshUI();

        Debug.Log(newState
            ? "Inventaris pemain dibuka!"
            : "Inventaris pemain ditutup!");
    }

    public void CloseInventory()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);
    }

    public void RefreshUI()
    {
        if (IngredientInventoryManager.Instance == null)
            return;

        if (ingredientAmountTexts == null)
            return;

        for (int i = 0; i < ingredientAmountTexts.Length; i++)
        {
            if (ingredientAmountTexts[i] == null)
                continue;

            IngredientType ingredient = (IngredientType)i;

            int amount = IngredientInventoryManager.Instance
                .GetPlayerAmount(ingredient);

            ingredientAmountTexts[i].text = amount.ToString();
        }
    }
}
