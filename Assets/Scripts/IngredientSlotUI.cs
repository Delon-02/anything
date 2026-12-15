
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class IngredientSlotUI : MonoBehaviour
{
    [Header("Data Bahan")]
    [SerializeField] private IngredientType ingredient;

    [Header("UI")]
    [SerializeField] private TMP_Text ingredientName;
    [SerializeField] private TMP_Text fridgeAmountText;
    [SerializeField] private TMP_Text playerAmountText;
    [SerializeField] private TMP_InputField amountInput;
    [SerializeField] private Button takeButton;

    private bool isTaking;

    private void Awake()
    {
        // Mengatur nama bahan
        if (ingredientName != null)
        {
            ingredientName.text = GetIngredientName();
        }

        // Menghubungkan tombol AMBIL
        if (takeButton != null)
        {
            takeButton.onClick.RemoveListener(TakeIngredient);
            takeButton.onClick.AddListener(TakeIngredient);
        }
    }

    private void OnEnable()
    {
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (takeButton != null)
        {
            takeButton.onClick.RemoveListener(TakeIngredient);
        }
    }

    private string GetIngredientName()
    {
        switch (ingredient)
        {
            case IngredientType.Flour:
                return "Tepung";

            case IngredientType.Butter:
                return "Mentega";

            case IngredientType.Sugar:
                return "Gula";

            case IngredientType.Salt:
                return "Garam";

            case IngredientType.Yeast:
                return "Ragi";

            case IngredientType.Milk:
                return "Susu";

            case IngredientType.MatchaPowder:
                return "Bubuk Matcha";

            case IngredientType.Water:
                return "Air";

            default:
                return ingredient.ToString();
        }
    }

    // Fungsi tombol AMBIL
    public void TakeIngredient()
    {
        if (isTaking)
            return;

        if (IngredientInventoryManager.Instance == null)
        {
            Debug.LogError(
                "IngredientInventoryManager tidak ditemukan!"
            );

            return;
        }

        if (amountInput == null)
        {
            Debug.LogError(
                "Amount Input belum dihubungkan pada " + gameObject.name
            );

            return;
        }

        if (!int.TryParse(amountInput.text, out int amount) ||
            amount <= 0)
        {
            Debug.LogWarning(
                "Masukkan jumlah pengambilan yang valid!"
            );

            return;
        }

        isTaking = true;

        if (takeButton != null)
            takeButton.interactable = false;

        bool success = IngredientInventoryManager.Instance
            .TakeFromFridge(ingredient, amount);

        if (success)
        {
            amountInput.text = "";

            Debug.Log(
                "Berhasil mengambil " + amount +
                " " + GetIngredientName()
            );
        }
        else
        {
            Debug.LogWarning(
                "Pengambilan " + GetIngredientName() +
                " gagal. Periksa jumlah dan stok kulkas."
            );
        }

        // Perbarui seluruh slot setelah transaksi
        if (InventoryUIManager.Instance != null)
        {
            InventoryUIManager.Instance.RefreshAllSlots();
        }
        else
        {
            RefreshUI();
        }

        isTaking = false;
    }

    // Memperbarui tampilan slot
    public void RefreshUI()
    {
        if (ingredientName != null)
        {
            ingredientName.text = GetIngredientName();
        }

        if (IngredientInventoryManager.Instance == null)
            return;

        int fridge = IngredientInventoryManager.Instance
            .GetFridgeAmount(ingredient);

        int player = IngredientInventoryManager.Instance
            .GetPlayerAmount(ingredient);

        if (fridgeAmountText != null)
        {
            fridgeAmountText.text = "Kulkas: " + fridge;
        }

        if (playerAmountText != null)
        {
            playerAmountText.text = "Tas: " + player;
        }

        if (takeButton != null)
        {
            takeButton.interactable = fridge > 0;
        }
    }
}
