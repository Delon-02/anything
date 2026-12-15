
public static class SellingSessionData
{
    public static bool HasActiveOrder { get; private set; }
    public static bool ServiceCompleted { get; private set; }

    public static ProductType OrderedProduct { get; private set; }

    public static void SetOrder(ProductType product)
    {
        OrderedProduct = product;
        HasActiveOrder = true;
        ServiceCompleted = false;
    }

    public static void CompleteService()
    {
        ServiceCompleted = true;
    }

    public static void ClearOrder()
    {
        HasActiveOrder = false;
        ServiceCompleted = false;
    }
}
