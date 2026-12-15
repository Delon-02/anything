using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public abstract string InteractionName { get; }

    public abstract void Interact(
        PlayerInventory inventory
    );
}