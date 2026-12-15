using UnityEngine;
using UnityEngine.UI;

public class MoneyHUD : MonoBehaviour
{
    [Header("Money Display")]
    [SerializeField] private Text moneyText;

    private void Update()
    {
        if (BakeryStockManager.Instance == null)
            return;

        int money = BakeryStockManager.Instance.Money;

        if (moneyText != null)
        {
            moneyText.text = "Rp " +
                money.ToString("N0");
        }
    }
}