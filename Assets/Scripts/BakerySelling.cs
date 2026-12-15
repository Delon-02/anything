using UnityEngine;

public class BakerySelling : MonoBehaviour
{
    public int Money { get; private set; }

    public bool SellCroissant()
    {
        if (!BakeryStockManager.Instance.TrySellCroissant(
            out int price))
        {
            Debug.Log("Stok Croissant habis!");
            return false;
        }

        ReceivePayment(price);
        Debug.Log("Croissant terjual seharga Rp" + price);

        return true;
    }

    public bool SellMatcha()
    {
        if (!BakeryStockManager.Instance.TrySellMatcha(
            out int price))
        {
            Debug.Log("Stok Matcha habis!");
            return false;
        }

        ReceivePayment(price);
        Debug.Log("Matcha terjual seharga Rp" + price);

        return true;
    }

    private void ReceivePayment(int amount)
    {
        BakeryStockManager.Instance.AddMoney(amount);

        Debug.Log(
            "Uang sekarang: Rp" +
            BakeryStockManager.Instance.Money
        );
    }
}