
using UnityEngine;

public class FridgeInteractable : InteractableObject
{
    [Header("Panel Kulkas")]
    [SerializeField] private GameObject fridgePanel;

    private bool isOpen;

    private void Start()
    {
        if (fridgePanel != null)
        {
            fridgePanel.SetActive(false);
        }
    }

    public override void Interact()
    {
        if (fridgePanel == null)
        {
            Debug.LogError("Fridge Panel belum dipasang!");
            return;
        }

        isOpen = !fridgePanel.activeSelf;
        fridgePanel.SetActive(isOpen);

        Debug.Log(
            isOpen ? "Panel kulkas dibuka!" : "Panel kulkas ditutup!"
        );
    }

    public void ClosePanel()
    {
        isOpen = false;

        if (fridgePanel != null)
        {
            fridgePanel.SetActive(false);
        }
    }
}
