
using UnityEngine;

public class IngredientInventoryTest : MonoBehaviour
{
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            IngredientInventoryManager.Instance
                .TakeFromFridge(IngredientType.Flour, 5);
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            IngredientInventoryManager.Instance
                .ConsumeIngredient(IngredientType.Flour, 2);
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            Debug.Log(
                "Stok kulkas: " +
                IngredientInventoryManager.Instance
                    .GetFridgeAmount(IngredientType.Flour)
            );

            Debug.Log(
                "Inventaris pemain: " +
                IngredientInventoryManager.Instance
                    .GetPlayerAmount(IngredientType.Flour)
            );
        }
    }
}
