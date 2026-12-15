using UnityEngine;
using TMPro;

public class PreparationFlourTest : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private TMP_Text flourAmountText;

    [Header("Pengaturan Bahan")]
    [SerializeField] private int maxFlour = 5;

    private int flourOnTable = 0;

    private void OnEnable()
    {
        UpdateUI();
    }

    public void AddFlour()
    {
        if (IngredientInventoryManager.Instance == null)
        {
            Debug.LogError("IngredientInventoryManager tidak ditemukan!");
            return;
        }

        if (flourOnTable >= maxFlour)
        {
            Debug.Log("Jumlah Flour di meja sudah mencukupi.");
            return;
        }

        bool success = IngredientInventoryManager.Instance
            .ConsumeIngredient(IngredientType.Flour, 1);

        if (!success)
        {
            Debug.LogWarning("Flour di inventaris pemain tidak mencukupi!");
            UpdateUI();
            return;
        }

        flourOnTable++;

        Debug.Log("1 Flour berhasil dipindahkan ke Preparation Table.");

        UpdateUI();
    }

    public void RemoveFlour()
    {
        if (flourOnTable <= 0)
        {
            Debug.Log("Tidak ada Flour yang bisa dikembalikan.");
            return;
        }

        if (IngredientInventoryManager.Instance == null)
        {
            Debug.LogError("IngredientInventoryManager tidak ditemukan!");
            return;
        }

        bool success = IngredientInventoryManager.Instance
            .ReturnIngredient(IngredientType.Flour, 1);

        if (!success)
        {
            Debug.LogError("Gagal mengembalikan Flour!");
            return;
        }

        flourOnTable--;

        Debug.Log("1 Flour berhasil dikembalikan ke inventaris.");

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (flourAmountText == null)
            return;

        int playerFlour = 0;

        if (IngredientInventoryManager.Instance != null)
        {
            playerFlour = IngredientInventoryManager.Instance
                .GetPlayerAmount(IngredientType.Flour);
        }

        flourAmountText.text =
            "Flour di meja: " + flourOnTable + "/" + maxFlour +
            " | Inventaris: " + playerFlour;
    }

    private void OnDisable()
    {
        // Kembalikan Flour jika panel ditutup sebelum proses memasak.
        if (flourOnTable > 0 &&
            IngredientInventoryManager.Instance != null)
        {
            IngredientInventoryManager.Instance.ReturnIngredient(
                IngredientType.Flour,
                flourOnTable
            );

            flourOnTable = 0;
        }
    }
}