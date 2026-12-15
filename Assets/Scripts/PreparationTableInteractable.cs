
using UnityEngine;

public class PreparationTableInteractable : InteractableObject
{
    public override void Interact()
    {
        if (PreparationUIManager.Instance == null)
        {
            Debug.LogError("PreparationUIManager tidak ditemukan!");
            return;
        }

        PreparationUIManager.Instance.OpenPanel();
    }
}
