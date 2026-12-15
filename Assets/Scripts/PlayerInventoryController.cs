
using UnityEngine;
using TMPro;

public class PlayerInventoryController : MonoBehaviour
{
    public static PlayerInventoryController Instance { get; private set; }

    [Header("Panel Inventaris")]
    [SerializeField] private GameObject inventoryPanel;

    [Header("Jumlah Bahan")]
    [SerializeField] private TMP_Text[] ingredientAmountTexts;

    private void Awake()
    {
        Instance = this;

        if (inventoryPanel == null)
        {
            Debug.LogError("Inventory Panel belum dipasang!");
            return;
        }

        inventoryPanel.SetActive(false);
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
        if (inventoryPanel == null) return;

        bool newState = !inventoryPanel.activeSelf;
        inventoryPanel.SetActive(newState);

        if (newState)
            RefreshUI();

        Debug.Log("Inventory terbuka: " + newState);
    }

    public void CloseInventory()
    {
        if (inventoryPanel != null)
            inventoryPanel.SetActive(false);
    }

    public void RefreshUI()
    {
        if (IngredientInventoryManager.Instance == null) return;

        for (int i = 0; i < ingredientAmountTexts.Length; i++)
        {
            if (ingredientAmountTexts[i] == null) continue;

            IngredientType ingredient = (IngredientType)i;

            int amount = IngredientInventoryManager.Instance
                .GetPlayerAmount(ingredient);

            ingredientAmountTexts[i].text = amount.ToString();
        }
    }
}
