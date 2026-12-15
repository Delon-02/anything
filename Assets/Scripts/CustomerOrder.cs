
using System.Collections.Generic;
using UnityEngine;

public enum ProductType
{
    Croissant,
    Matcha
}

public class CustomerOrder : MonoBehaviour
{
    [Header("Customer Order")]
    [SerializeField] private bool randomizeOnSpawn = true;

    [Range(0f, 1f)]
    [SerializeField] private float twoProductChance = 0.5f;

    [SerializeField] private ProductType[] orderedProducts;

    private bool isCompleted;

    public ProductType OrderedProduct =>
        orderedProducts != null && orderedProducts.Length > 0
        ? orderedProducts[0]
        : ProductType.Croissant;

    public IReadOnlyList<ProductType> OrderedProducts => orderedProducts;

    public bool IsCompleted => isCompleted;

    private void Awake()
    {
        if (randomizeOnSpawn)
            GenerateOrder();
    }

    public void GenerateOrder()
    {
        isCompleted = false;

        if (Random.value < twoProductChance)
        {
            orderedProducts = new ProductType[]
            {
                ProductType.Croissant,
                ProductType.Matcha
            };
        }
        else
        {
            orderedProducts = new ProductType[]
            {
                (ProductType)Random.Range(0, 2)
            };
        }
    }

    public bool HasProduct(ProductType product)
    {
        if (isCompleted || orderedProducts == null)
            return false;

        foreach (ProductType item in orderedProducts)
        {
            if (item == product)
                return true;
        }

        return false;
    }

    public bool Matches(ProductType product)
    {
        return HasProduct(product);
    }

    public void MarkCompleted()
    {
        isCompleted = true;
    }
}
