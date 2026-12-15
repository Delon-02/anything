using UnityEngine;

public class BakeryProduction : MonoBehaviour
{
    public void CompleteCroissant(ProductQuality quality)
    {
        if (quality == ProductQuality.Failed)
        {
            Debug.Log("Croissant gagal dibuat!");
            return;
        }

        if (BakeryStockManager.Instance.AddCroissant(quality))
        {
            Debug.Log("Croissant masuk stok: " + quality);
        }
        else
        {
            Debug.Log("Stok Croissant sudah penuh!");
        }
    }

    public void CompleteMatcha(ProductQuality quality)
    {
        if (quality == ProductQuality.Failed)
        {
            Debug.Log("Matcha gagal dibuat!");
            return;
        }

        if (BakeryStockManager.Instance.AddMatcha(quality))
        {
            Debug.Log("Matcha masuk stok: " + quality);
        }
        else
        {
            Debug.Log("Stok Matcha sudah penuh!");
        }
    }
}