using UnityEngine;

public class BakeryStockManager : MonoBehaviour
{
    public static BakeryStockManager Instance { get; private set; }

    [Header("Ekonomi")]
    [SerializeField] private int initialMoney = 0;

    public int Money { get; private set; }
    [Header("Kapasitas")]
    [SerializeField] private int maxStock = 20;

    [Header("Stok Awal")]
    [SerializeField] private int initialCroissant = 10;
    [SerializeField] private int initialMatcha = 10;

    [Header("Harga Croissant")]
    [SerializeField] private int croissantPerfectPrice = 15000;
    [SerializeField] private int croissantGoodPrice = 10000;

    [Header("Harga Matcha")]
    [SerializeField] private int matchaPerfectPrice = 18000;
    [SerializeField] private int matchaGoodPrice = 12000;

    [ContextMenu("RESET ALL BAKERY DATA")]
    private void ResetAllBakeryData()
    {
    PlayerPrefs.DeleteKey(SAVE_KEY + "Money");
    PlayerPrefs.DeleteKey(SAVE_KEY + "Initialized");

    PlayerPrefs.DeleteKey(SAVE_KEY + "CP");
    PlayerPrefs.DeleteKey(SAVE_KEY + "CG");

    PlayerPrefs.DeleteKey(SAVE_KEY + "MP");
    PlayerPrefs.DeleteKey(SAVE_KEY + "MG");

    PlayerPrefs.Save();

    Debug.Log("Semua data Bakery berhasil dihapus. Jalankan ulang game.");
    }
    private int croissantPerfect;
    private int croissantGood;
    private int matchaPerfect;
    private int matchaGood;

    public int CroissantStock => croissantPerfect + croissantGood;
    public int MatchaStock => matchaPerfect + matchaGood;

    public int MaxStock => maxStock;

    private const string SAVE_KEY = "BakeryStock_";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadStock();
    }

    private void LoadStock()
    {
        Money = PlayerPrefs.GetInt(SAVE_KEY + "Money", initialMoney);
        if (PlayerPrefs.HasKey(SAVE_KEY + "Initialized"))
        {
            croissantPerfect = PlayerPrefs.GetInt(SAVE_KEY + "CP");
            croissantGood = PlayerPrefs.GetInt(SAVE_KEY + "CG");
            matchaPerfect = PlayerPrefs.GetInt(SAVE_KEY + "MP");
            matchaGood = PlayerPrefs.GetInt(SAVE_KEY + "MG");
        }
        else
        {
            croissantGood = Mathf.Clamp(initialCroissant, 0, maxStock);
            matchaGood = Mathf.Clamp(initialMatcha, 0, maxStock);

            SaveStock();
        }
    }

    public void AddMoney(int amount)
    {
    if (amount <= 0) return;

    Money += amount;
    SaveStock();
    }
    private void SaveStock()
    {
        PlayerPrefs.SetInt(SAVE_KEY + "Money", Money);
        PlayerPrefs.SetInt(SAVE_KEY + "Initialized", 1);

        PlayerPrefs.SetInt(SAVE_KEY + "CP", croissantPerfect);
        PlayerPrefs.SetInt(SAVE_KEY + "CG", croissantGood);

        PlayerPrefs.SetInt(SAVE_KEY + "MP", matchaPerfect);
        PlayerPrefs.SetInt(SAVE_KEY + "MG", matchaGood);

        PlayerPrefs.Save();
    }

    public bool AddCroissant(ProductQuality quality)
    {
        if (quality == ProductQuality.Failed ||
            quality == ProductQuality.None ||
            CroissantStock >= maxStock)
            return false;

        if (quality == ProductQuality.Perfect)
            croissantPerfect++;
        else
            croissantGood++;

        SaveStock();
        return true;
    }

    public bool AddMatcha(ProductQuality quality)
    {
        if (quality == ProductQuality.Failed ||
            quality == ProductQuality.None ||
            MatchaStock >= maxStock)
            return false;

        if (quality == ProductQuality.Perfect)
            matchaPerfect++;
        else
            matchaGood++;

        SaveStock();
        return true;
    }

    public bool TrySellCroissant(out int price)
    {
        price = 0;

        if (CroissantStock <= 0)
            return false;

        if (croissantPerfect > 0)
        {
            croissantPerfect--;
            price = croissantPerfectPrice;
        }
        else
        {
            croissantGood--;
            price = croissantGoodPrice;
        }

        SaveStock();
        return true;
    }

    public bool TrySellMatcha(out int price)
    {
        price = 0;

        if (MatchaStock <= 0)
            return false;

        if (matchaPerfect > 0)
        {
            matchaPerfect--;
            price = matchaPerfectPrice;
        }
        else
        {
            matchaGood--;
            price = matchaGoodPrice;
        }

        SaveStock();
        return true;
    }
}