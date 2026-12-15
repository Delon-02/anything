
using UnityEngine;

public class InventoryUIManager : MonoBehaviour
{
    public static InventoryUIManager Instance { get; private set; }

    [Header("Slot Bahan di FridgePanel")]
    [SerializeField] private IngredientSlotUI[] ingredientSlots;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "InventoryUIManager duplikat ditemukan!"
            );

            // Hanya menonaktifkan komponen ini,
            // bukan menghancurkan seluruh Canvas.
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Memperbarui seluruh slot bahan
    public void RefreshAllSlots()
    {
        if (ingredientSlots == null ||
            ingredientSlots.Length == 0)
        {
            Debug.LogWarning(
                "Array Ingredient Slots belum diisi!"
            );

            return;
        }

        foreach (IngredientSlotUI slot in ingredientSlots)
        {
            if (slot != null)
            {
                slot.RefreshUI();
            }
        }
    }
}
