using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    public BakeryItem CurrentItem { get; private set; }

    public bool HasItem()
    {
        return CurrentItem != BakeryItem.None;
    }

    public bool HasItem(BakeryItem item)
    {
        return CurrentItem == item;
    }

    public bool AddItem(BakeryItem item)
    {
        if (HasItem() || item == BakeryItem.None)
            return false;

        CurrentItem = item;

        Debug.Log("Player mengambil: " + item);

        return true;
    }

    public bool RemoveItem(BakeryItem item)
    {
        if (CurrentItem != item)
            return false;

        CurrentItem = BakeryItem.None;

        return true;
    }

    public void ClearItem()
    {
        CurrentItem = BakeryItem.None;
    }
}