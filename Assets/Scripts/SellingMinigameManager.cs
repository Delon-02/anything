
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class SellingMinigameManager : MonoBehaviour
{
    [Header("Pesanan")]
    [SerializeField] private ProductType orderedProduct;

    [Header("UI References")]
    [SerializeField] private TMP_Text orderText;
    [SerializeField] private TMP_Text selectedText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private GameObject resultPanel;

    [Header("Customer System")]
    [SerializeField] private CustomerQueueManager queueManager;
    [SerializeField] private ServingTray ServingTray;

    private readonly List<ProductType> selectedProducts =
        new List<ProductType>();

    private bool transactionCompleted;
    private GameObject transactionCustomer;

    private void Awake()
    {
        if (queueManager == null)
            queueManager = FindObjectOfType<CustomerQueueManager>();
    }

    private void OnEnable()
    {
        if (queueManager != null)
            queueManager.OnActiveCustomerChanged +=
                HandleSelectedCustomerChanged;
    }

    private void OnDisable()
    {
        if (queueManager != null)
            queueManager.OnActiveCustomerChanged -=
                HandleSelectedCustomerChanged;
    }

    private void Start()
    {
        if (resultPanel != null)
            resultPanel.SetActive(false);

        HandleSelectedCustomerChanged(
            queueManager != null
            ? queueManager.SelectedCustomer
            : null
        );
    }

    private void HandleSelectedCustomerChanged(GameObject customer)
    {
        transactionCustomer = customer;

        selectedProducts.Clear();
        transactionCompleted = false;

        if (ServingTray != null)
            ServingTray.ClearTray();

        if (resultPanel != null)
            resultPanel.SetActive(false);

        UpdateUI();
    }

    public void LoadCustomerOrder(CustomerOrder customerOrder)
    {
        if (customerOrder == null)
            return;

        UpdateUI();
    }

    private void UpdateUI()
    {
        CustomerOrder order = transactionCustomer != null
            ? transactionCustomer.GetComponent<CustomerOrder>()
            : null;

        if (orderText != null)
        {
            if (order == null)
            {
                orderText.text = "PILIH PELANGGAN";
            }
            else
            {
                string orderString = "ORDER: ";

                foreach (ProductType product in order.OrderedProducts)
                    orderString += "1x " + product + "  ";

                orderText.text = orderString;
            }
        }

        if (selectedText != null)
        {
            selectedText.text = selectedProducts.Count > 0
                ? "SELECTED: " + string.Join(", ", selectedProducts)
                : "SELECTED: NONE";
        }
    }

    public void SelectCustomer(GameObject customer)
    {
        if (queueManager == null)
            return;

        queueManager.SelectCustomer(customer);
    }

    public bool CanSelectProduct(ProductType product)
    {
        if (transactionCompleted ||
            transactionCustomer == null ||
            selectedProducts.Count >= 2 ||
            selectedProducts.Contains(product))
            return false;

        CustomerOrder order =
            transactionCustomer.GetComponent<CustomerOrder>();

        return order != null && order.HasProduct(product);
    }

    public void TrySelectProduct(ProductType product)
    {
        if (!CanSelectProduct(product))
            return;

        selectedProducts.Add(product);
        UpdateUI();
    }

    public void ServeOrder()
    {
        if (transactionCompleted)
            return;

        if (transactionCustomer == null)
        {
            ShowResult("PILIH PELANGGAN TERLEBIH DAHULU");
            return;
        }

        if (selectedProducts.Count == 0)
        {
            ShowResult("MASUKKAN PRODUK TERLEBIH DAHULU");
            return;
        }

        CustomerOrder customerOrder =
            transactionCustomer.GetComponent<CustomerOrder>();

        if (customerOrder == null)
        {
            ShowResult("DATA PESANAN TIDAK DITEMUKAN");
            return;
        }

        if (BakeryStockManager.Instance == null)
        {
            ShowResult("STOCK MANAGER TIDAK DITEMUKAN");
            return;
        }

        int totalPrice = 0;
        int servedCount = 0;

        List<ProductType> successfullyServed =
            new List<ProductType>();

        foreach (ProductType product in selectedProducts)
        {
            int price;
            bool success;

            if (product == ProductType.Croissant)
            {
                success =
                    BakeryStockManager.Instance.TrySellCroissant(out price);
            }
            else
            {
                success =
                    BakeryStockManager.Instance.TrySellMatcha(out price);
            }

            if (!success)
                continue;

            totalPrice += price;
            servedCount++;

            successfullyServed.Add(product);
        }

        if (servedCount == 0)
        {
            ShowResult("STOK HABIS!");
            return;
        }

        BakeryStockManager.Instance.AddMoney(totalPrice);

        customerOrder.MarkCompleted();

        SellingSessionData.SetOrder(successfullyServed[0]);
        SellingSessionData.CompleteService();

        if (ServingTray != null)
            ServingTray.ClearTray();

        transactionCompleted = true;

        if (queueManager != null)
            queueManager.CompleteService(transactionCustomer);

        string result = servedCount == 2
            ? "PERFECT! +Rp" + totalPrice.ToString("N0")
            : "PESANAN DIBERIKAN! +Rp" + totalPrice.ToString("N0");

        ShowResult(result);

        transactionCustomer = null;
        selectedProducts.Clear();

        UpdateUI();
    }

    private void ShowResult(string message)
    {
        if (resultPanel != null)
            resultPanel.SetActive(true);

        if (resultText != null)
            resultText.text = message;
    }
}
