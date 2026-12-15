
using UnityEngine;

public enum IngredientType
{
    Flour,
    Butter,
    Sugar,
    Salt,
    Yeast,
    Milk,
    MatchaPowder,
    Water
}

public class IngredientInventoryManager : MonoBehaviour
{
    public static IngredientInventoryManager Instance { get; private set; }

    private const int INGREDIENT_COUNT = 8;

    [Header("Stok Awal Kulkas")]
    [SerializeField] private int[] initialFridgeStock =
    {
        20, // Flour
        15, // Butter
        20, // Sugar
        10, // Salt
        10, // Yeast
        15, // Milk
        15, // MatchaPowder
        20  // Water
    };

    private int[] fridgeStock = new int[INGREDIENT_COUNT];
    private int[] playerInventory = new int[INGREDIENT_COUNT];

    private bool initialized;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "IngredientInventoryManager duplikat ditemukan!"
            );

            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        InitializeInventory();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void InitializeInventory()
    {
        if (initialized)
            return;

        for (int i = 0; i < INGREDIENT_COUNT; i++)
        {
            int initialAmount = 0;

            if (initialFridgeStock != null &&
                i < initialFridgeStock.Length)
            {
                initialAmount = initialFridgeStock[i];
            }

            fridgeStock[i] = Mathf.Max(0, initialAmount);
            playerInventory[i] = 0;
        }

        initialized = true;

        Debug.Log("Ingredient Inventory berhasil dibuat!");
    }

    // Memastikan jenis bahan valid
    private bool TryGetIndex(
        IngredientType ingredient,
        out int index)
    {
        index = (int)ingredient;

        if (index < 0 || index >= INGREDIENT_COUNT)
        {
            Debug.LogError(
                "IngredientType tidak valid: " + ingredient
            );

            return false;
        }

        return true;
    }

    // Melihat stok bahan di kulkas
    public int GetFridgeAmount(IngredientType ingredient)
    {
        if (!TryGetIndex(ingredient, out int index))
            return 0;

        return fridgeStock[index];
    }

    // Melihat stok bahan milik pemain
    public int GetPlayerAmount(IngredientType ingredient)
    {
        if (!TryGetIndex(ingredient, out int index))
            return 0;

        return playerInventory[index];
    }

    // Mengambil bahan dari kulkas ke inventaris pemain
    public bool TakeFromFridge(
        IngredientType ingredient,
        int amount)
    {
        if (!TryGetIndex(ingredient, out int index))
            return false;

        if (amount <= 0)
        {
            Debug.LogWarning(
                "Jumlah pengambilan harus lebih dari 0!"
            );

            return false;
        }

        if (fridgeStock[index] < amount)
        {
            Debug.LogWarning(
                "Stok kulkas tidak mencukupi!"
            );

            return false;
        }

        // Mencegah overflow pada inventaris pemain
        if (amount > int.MaxValue - playerInventory[index])
        {
            Debug.LogWarning(
                "Jumlah inventaris melebihi batas maksimum!"
            );

            return false;
        }

        // Pemindahan data dilakukan setelah semua validasi lolos
        fridgeStock[index] -= amount;
        playerInventory[index] += amount;

        Debug.Log(
            "Berhasil mengambil " + amount +
            " " + ingredient +
            ". Stok kulkas: " + fridgeStock[index] +
            ". Inventaris pemain: " + playerInventory[index]
        );

        return true;
    }

    
// Mengembalikan bahan ke inventaris pemain
public bool ReturnIngredient(
    IngredientType ingredient,
    int amount)
{
    if (!TryGetIndex(ingredient, out int index))
        return false;

    if (amount <= 0)
        return false;

    // Mencegah jumlah inventaris melebihi batas integer
    if (amount > int.MaxValue - playerInventory[index])
        return false;

    playerInventory[index] += amount;

    Debug.Log(
        "Berhasil mengembalikan " + amount +
        " " + ingredient +
        ". Jumlah inventaris: " + playerInventory[index]
    );

    return true;
}

    // Menggunakan bahan dari inventaris pemain
    public bool ConsumeIngredient(
        IngredientType ingredient,
        int amount)
    {
        if (!TryGetIndex(ingredient, out int index))
            return false;

        if (amount <= 0)
        {
            Debug.LogWarning(
                "Jumlah penggunaan harus lebih dari 0!"
            );

            return false;
        }

        if (playerInventory[index] < amount)
        {
            Debug.LogWarning(
                "Bahan di inventaris tidak mencukupi!"
            );

            return false;
        }

        playerInventory[index] -= amount;

        Debug.Log(
            "Berhasil menggunakan " + amount +
            " " + ingredient +
            ". Sisa inventaris: " + playerInventory[index]
        );

        return true;
    }
}
