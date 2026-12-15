using UnityEngine;
using UnityEngine.UI;

public class BakeryStockUI : MonoBehaviour
{
    [Header("Stock Bar")]
    [SerializeField] private Image croissantBarFill;
    [SerializeField] private Image matchaBarFill;

    [Header("Stock Text")]
    [SerializeField] private Text croissantText;
    [SerializeField] private Text matchaText;

    private void Update()
    {
        if (BakeryStockManager.Instance == null)
            return;

        BakeryStockManager stock = BakeryStockManager.Instance;

        // Update teks stok
        if (croissantText != null)
        {
            croissantText.text =
                "Croissant: " +
                stock.CroissantStock + "/" +
                stock.MaxStock;
        }

        if (matchaText != null)
        {
            matchaText.text =
                "Matcha: " +
                stock.MatchaStock + "/" +
                stock.MaxStock;
        }

        // Update progress bar
        UpdateBar(
            croissantBarFill,
            stock.CroissantStock,
            stock.MaxStock
        );

        UpdateBar(
            matchaBarFill,
            stock.MatchaStock,
            stock.MaxStock
        );
    }

    private void UpdateBar(Image bar, int current, int maximum)
    {
        if (bar == null)
            return;

        if (maximum <= 0)
        {
            bar.fillAmount = 0f;
            return;
        }

        bar.fillAmount = Mathf.Clamp01(
            (float)current / maximum
        );
    }
}