
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PreparationRecipeManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text recipeTitleText;
    [SerializeField] private TMP_Text ingredientListText;
    [SerializeField] private TMP_Dropdown ingredientDropdown;
    [SerializeField] private Button startCookingButton;

    private Dictionary<IngredientType, int> requirements =
        new Dictionary<IngredientType, int>();

    private Dictionary<IngredientType, int> preparedIngredients =
        new Dictionary<IngredientType, int>();

    private List<IngredientType> availableIngredients =
        new List<IngredientType>();

    private IngredientType selectedIngredient;

    private string currentRecipeName = "";

    private bool hasSelectedRecipe = false;

    public string CurrentRecipeName => currentRecipeName;

    private void Awake()
    {
        if (ingredientDropdown != null)
        {
            ingredientDropdown.onValueChanged.AddListener(
                OnIngredientSelected
            );
        }

        UpdateUI();
    }

    private void OnDestroy()
    {
        if (ingredientDropdown != null)
        {
            ingredientDropdown.onValueChanged.RemoveListener(
                OnIngredientSelected
            );
        }
    }

    // =====================================
    // SELECT CROISSANT
    // =====================================

    public void SelectCroissant()
    {
        ReturnAllIngredients();

        requirements.Clear();
        preparedIngredients.Clear();

        currentRecipeName = "Croissant";

        AddRequirement(IngredientType.Flour, 5);
        AddRequirement(IngredientType.Butter, 4);
        AddRequirement(IngredientType.Sugar, 2);
        AddRequirement(IngredientType.Salt, 1);
        AddRequirement(IngredientType.Yeast, 1);
        AddRequirement(IngredientType.Milk, 2);
        AddRequirement(IngredientType.Water, 2);

        hasSelectedRecipe = true;

        SetupIngredientDropdown();
        UpdateUI();

        Debug.Log("Resep Croissant dipilih.");
    }

    // =====================================
    // SELECT MATCHA
    // =====================================

    public void SelectMatcha()
    {
        ReturnAllIngredients();

        requirements.Clear();
        preparedIngredients.Clear();

        currentRecipeName = "Matcha";

        AddRequirement(IngredientType.MatchaPowder, 2);
        AddRequirement(IngredientType.Milk, 3);
        AddRequirement(IngredientType.Sugar, 3);
        AddRequirement(IngredientType.Water, 2);

        hasSelectedRecipe = true;

        SetupIngredientDropdown();
        UpdateUI();

        Debug.Log("Resep Matcha dipilih.");
    }

    // =====================================
    // ADD REQUIREMENT
    // =====================================

    private void AddRequirement(
        IngredientType ingredient,
        int amount)
    {
        requirements.Add(ingredient, amount);

        preparedIngredients[ingredient] = 0;
    }

    // =====================================
    // SETUP DROPDOWN
    // =====================================

    private void SetupIngredientDropdown()
    {
        availableIngredients.Clear();

        if (currentRecipeName == "Croissant")
        {
            availableIngredients.Add(IngredientType.Flour);
            availableIngredients.Add(IngredientType.Butter);
            availableIngredients.Add(IngredientType.Sugar);
            availableIngredients.Add(IngredientType.Salt);
            availableIngredients.Add(IngredientType.Yeast);
            availableIngredients.Add(IngredientType.Milk);
            availableIngredients.Add(IngredientType.Water);
        }
        else if (currentRecipeName == "Matcha")
        {
            availableIngredients.Add(IngredientType.MatchaPowder);
            availableIngredients.Add(IngredientType.Milk);
            availableIngredients.Add(IngredientType.Sugar);
            availableIngredients.Add(IngredientType.Water);
        }

        if (ingredientDropdown == null)
        {
            Debug.LogError(
                "Ingredient Dropdown belum dihubungkan!"
            );

            return;
        }

        List<string> options = new List<string>();

        foreach (IngredientType ingredient in availableIngredients)
        {
            options.Add(ingredient.ToString());
        }

        ingredientDropdown.ClearOptions();
        ingredientDropdown.AddOptions(options);

        if (availableIngredients.Count > 0)
        {
            ingredientDropdown.SetValueWithoutNotify(0);

            selectedIngredient = availableIngredients[0];

            ingredientDropdown.RefreshShownValue();
        }

        Debug.Log(
            "Dropdown " + currentRecipeName +
            " memiliki " + options.Count + " bahan."
        );
    }

    // =====================================
    // SELECT INGREDIENT
    // =====================================

    private void OnIngredientSelected(int index)
    {
        if (index < 0 || index >= availableIngredients.Count)
            return;

        selectedIngredient = availableIngredients[index];

        UpdateUI();
    }

    // =====================================
    // ADD INGREDIENT
    // =====================================

    public void AddSelectedIngredient()
    {
        if (!hasSelectedRecipe)
            return;

        if (IngredientInventoryManager.Instance == null)
        {
            Debug.LogError(
                "IngredientInventoryManager tidak ditemukan!"
            );

            return;
        }

        if (!requirements.ContainsKey(selectedIngredient))
            return;

        int currentAmount =
            preparedIngredients[selectedIngredient];

        int requiredAmount =
            requirements[selectedIngredient];

        if (currentAmount >= requiredAmount)
        {
            Debug.Log("Jumlah bahan sudah mencukupi.");
            return;
        }

        bool success =
            IngredientInventoryManager.Instance.ConsumeIngredient(
                selectedIngredient,
                1
            );

        if (!success)
        {
            Debug.LogWarning(
                "Stok " + selectedIngredient +
                " tidak mencukupi."
            );

            return;
        }

        preparedIngredients[selectedIngredient]++;

        UpdateUI();

        Debug.Log(
            selectedIngredient + " berhasil ditambahkan."
        );
    }

    // =====================================
    // REMOVE INGREDIENT
    // =====================================

    public void RemoveSelectedIngredient()
    {
        if (!hasSelectedRecipe)
            return;

        if (!preparedIngredients.ContainsKey(selectedIngredient))
            return;

        if (preparedIngredients[selectedIngredient] <= 0)
            return;

        if (IngredientInventoryManager.Instance == null)
        {
            Debug.LogError(
                "IngredientInventoryManager tidak ditemukan!"
            );

            return;
        }

        bool success =
            IngredientInventoryManager.Instance.ReturnIngredient(
                selectedIngredient,
                1
            );

        if (!success)
            return;

        preparedIngredients[selectedIngredient]--;

        UpdateUI();

        Debug.Log(
            selectedIngredient + " berhasil dikembalikan."
        );
    }

    // =====================================
    // RETURN ALL INGREDIENTS
    // =====================================

    private void ReturnAllIngredients()
    {
        if (IngredientInventoryManager.Instance == null)
            return;

        foreach (IngredientType ingredient in
                 new List<IngredientType>(preparedIngredients.Keys))
        {
            int amount = preparedIngredients[ingredient];

            if (amount <= 0)
                continue;

            bool success =
                IngredientInventoryManager.Instance.ReturnIngredient(
                    ingredient,
                    amount
                );

            if (success)
            {
                preparedIngredients[ingredient] = 0;
            }
            else
            {
                Debug.LogError(
                    "Gagal mengembalikan " + ingredient
                );
            }
        }
    }

    // =====================================
    // CHECK RECIPE
    // =====================================

    public bool IsRecipeComplete()
    {
        if (!hasSelectedRecipe)
            return false;

        foreach (var ingredient in requirements)
        {
            if (preparedIngredients[ingredient.Key] <
                ingredient.Value)
            {
                return false;
            }
        }

        return true;
    }

    // =====================================
    // COMMIT RECIPE
    // =====================================

    public bool TryCommitRecipe(out string recipeName)
    {
        recipeName = "";

        if (!IsRecipeComplete())
        {
            Debug.LogWarning(
                "Bahan resep belum lengkap!"
            );

            return false;
        }

        recipeName = currentRecipeName;

        // Bahan sudah dikonsumsi dari inventaris
        // ketika dipindahkan ke meja.
        // Jangan mengurangi inventaris lagi.

        requirements.Clear();
        preparedIngredients.Clear();
        availableIngredients.Clear();

        hasSelectedRecipe = false;
        currentRecipeName = "";

        if (ingredientDropdown != null)
        {
            ingredientDropdown.ClearOptions();
        }

        UpdateUI();

        Debug.Log(
            "Resep berhasil dikomit: " + recipeName
        );

        return true;
    }

    // =====================================
    // UPDATE UI
    // =====================================

    private void UpdateUI()
    {
        if (recipeTitleText != null)
        {
            recipeTitleText.text =
                hasSelectedRecipe
                ? currentRecipeName
                : "Pilih Resep";
        }

        if (ingredientListText != null)
        {
            StringBuilder display = new StringBuilder();

            foreach (IngredientType ingredient in availableIngredients)
            {
                if (!requirements.ContainsKey(ingredient))
                    continue;

                int prepared =
                    preparedIngredients[ingredient];

                int required =
                    requirements[ingredient];

                display.AppendLine(
                    ingredient + ": " +
                    prepared + "/" + required
                );
            }

            ingredientListText.text = display.ToString();
        }

        if (startCookingButton != null)
        {
            startCookingButton.interactable =
                IsRecipeComplete();
        }
    }

    // =====================================
    // PANEL CLOSED
    // =====================================

    private void OnDisable()
    {
        ReturnAllIngredients();
    }
}
