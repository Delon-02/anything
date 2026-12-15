
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CookingManager : MonoBehaviour
{
    [Header("Manager References")]
    [SerializeField]
    private PreparationRecipeManager preparationManager;

    [Header("UI References")]
    [SerializeField]
    private TMP_Text cookingStatusText;

    [SerializeField]
    private TMP_Text cookingTimerText;

    [SerializeField]
    private Button finishCookingButton;

    [Header("Cooking Duration")]
    [SerializeField]
    private float croissantCookingTime = 30f;

    [SerializeField]
    private float matchaCookingTime = 25f;

    [Header("Quality Settings")]
    [SerializeField]
    private float perfectWindow = 0.75f;

    [SerializeField]
    private float goodWindow = 2f;

    private float elapsedTime;
    private float targetCookingTime;

    private string activeRecipeName = "";

    private bool isCooking = false;

    private Coroutine cookingCoroutine;

    public bool IsCooking => isCooking;

    private void Awake()
    {
        if (finishCookingButton != null)
        {
            finishCookingButton.onClick.AddListener(
                FinishCooking
            );

            finishCookingButton.interactable = false;
        }

        UpdateTimerUI();

        SetStatus("Siap memasak.");
    }

    private void OnDestroy()
    {
        if (finishCookingButton != null)
        {
            finishCookingButton.onClick.RemoveListener(
                FinishCooking
            );
        }
    }

    // =====================================
    // START COOKING
    // =====================================

    public void StartCooking()
    {
        if (isCooking)
            return;

        if (preparationManager == null)
        {
            Debug.LogError(
                "PreparationRecipeManager belum dihubungkan!"
            );

            return;
        }

        if (IngredientInventoryManager.Instance == null)
        {
            Debug.LogError(
                "IngredientInventoryManager tidak ditemukan!"
            );

            return;
        }

        if (BakeryStockManager.Instance == null)
        {
            Debug.LogError(
                "BakeryStockManager tidak ditemukan!"
            );

            return;
        }

        if (!preparationManager.IsRecipeComplete())
        {
            SetStatus("Bahan resep belum lengkap.");

            return;
        }

        // Simpan nama resep sebelum commit.
        string recipeName =
            preparationManager.CurrentRecipeName;

        // Tentukan durasi berdasarkan resep.
        if (recipeName == "Croissant")
        {
            targetCookingTime = croissantCookingTime;
        }
        else if (recipeName == "Matcha")
        {
            targetCookingTime = matchaCookingTime;
        }
        else
        {
            Debug.LogError(
                "Resep tidak dikenal: " + recipeName
            );

            return;
        }

        // Periksa kapasitas sebelum mengonsumsi bahan.
        if (!HasAvailableStock(recipeName))
        {
            SetStatus("Stok produk sudah penuh.");

            return;
        }

        // Commit bahan satu kali.
        if (!preparationManager.TryCommitRecipe(out recipeName))
        {
            SetStatus("Gagal memulai proses memasak.");

            return;
        }

        activeRecipeName = recipeName;

        elapsedTime = 0f;
        isCooking = true;

        if (finishCookingButton != null)
        {
            finishCookingButton.interactable = true;
        }

        SetStatus(
            "Memasak " + activeRecipeName + "..."
        );

        UpdateTimerUI();

        cookingCoroutine = StartCoroutine(
            CookingTimer()
        );

        Debug.Log(
            "Memulai memasak " + activeRecipeName
        );
    }

    // =====================================
    // CHECK STOCK CAPACITY
    // =====================================

    private bool HasAvailableStock(string recipeName)
    {
        if (recipeName == "Croissant")
        {
            return BakeryStockManager.Instance.CroissantStock
                < BakeryStockManager.Instance.MaxStock;
        }

        if (recipeName == "Matcha")
        {
            return BakeryStockManager.Instance.MatchaStock
                < BakeryStockManager.Instance.MaxStock;
        }

        return false;
    }

    // =====================================
    // TIMER
    // =====================================

    private IEnumerator CookingTimer()
    {
        while (isCooking)
        {
            elapsedTime += Time.deltaTime;

            UpdateTimerUI();

            // Batas waktu memasak terlewat.
            if (elapsedTime >= targetCookingTime + goodWindow)
            {
                CompleteCooking(ProductQuality.Failed);

                yield break;
            }

            yield return null;
        }
    }

    // =====================================
    // FINISH COOKING
    // =====================================

    public void FinishCooking()
    {
        if (!isCooking)
            return;

        float difference = Mathf.Abs(
            elapsedTime - targetCookingTime
        );

        ProductQuality quality;

        if (difference <= perfectWindow)
        {
            quality = ProductQuality.Perfect;
        }
        else if (difference <= goodWindow)
        {
            quality = ProductQuality.Good;
        }
        else
        {
            quality = ProductQuality.Failed;
        }

        CompleteCooking(quality);
    }

    // =====================================
    // COMPLETE COOKING
    // =====================================

    private void CompleteCooking(ProductQuality quality)
    {
        if (!isCooking)
            return;

        // Mengunci proses agar tidak menghasilkan produk ganda.
        isCooking = false;

        if (cookingCoroutine != null)
        {
            StopCoroutine(cookingCoroutine);

            cookingCoroutine = null;
        }

        if (finishCookingButton != null)
        {
            finishCookingButton.interactable = false;
        }

        // Masakan gagal tidak masuk stok.
        if (quality == ProductQuality.Failed)
        {
            SetStatus(
                activeRecipeName + " gagal dimasak!"
            );

            Debug.LogWarning(
                activeRecipeName + " menghasilkan Failed."
            );

            activeRecipeName = "";

            UpdateTimerUI();

            return;
        }

        bool success = false;

        // Masukkan produk ke BakeryStockManager.
        if (activeRecipeName == "Croissant")
        {
            success =
                BakeryStockManager.Instance.AddCroissant(
                    quality
                );
        }
        else if (activeRecipeName == "Matcha")
        {
            success =
                BakeryStockManager.Instance.AddMatcha(
                    quality
                );
        }

        if (!success)
        {
            SetStatus(
                "Gagal menyimpan produk ke stok bakery."
            );

            Debug.LogError(
                "Produk gagal ditambahkan ke BakeryStockManager."
            );

            activeRecipeName = "";

            return;
        }

        SetStatus(
            activeRecipeName +
            " berhasil dibuat! Kualitas: " + quality
        );

        Debug.Log(
            activeRecipeName +
            " berhasil ditambahkan ke stok. Kualitas: " +
            quality
        );

        activeRecipeName = "";

        UpdateTimerUI();
    }

    // =====================================
    // TIMER UI
    // =====================================

    private void UpdateTimerUI()
    {
        if (cookingTimerText == null)
            return;

        if (!isCooking)
        {
            cookingTimerText.text = "0.0 s";

            return;
        }

        cookingTimerText.text =
            elapsedTime.ToString("F1") + " / " +
            targetCookingTime.ToString("F1") + " s";
    }

    // =====================================
    // STATUS UI
    // =====================================

    private void SetStatus(string message)
    {
        if (cookingStatusText != null)
        {
            cookingStatusText.text = message;
        }

        Debug.Log(message);
    }
}
