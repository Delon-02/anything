
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [Header("Pengaturan Interaksi")]
    [SerializeField] private Transform interactionPoint;
    [SerializeField] private float interactionRadius = 3f;

    [Header("UI Android")]
    [SerializeField] private GameObject interactionButton;

    private InteractableObject currentTarget;
    private SceneTransitionDoor currentDoor;

    private void Start()
    {
        if (interactionButton != null)
            interactionButton.SetActive(false);

        if (interactionPoint == null)
            Debug.LogWarning("InteractionPoint belum dipasang!");

        Debug.Log("PlayerInteraction aktif!");
    }

    private void Update()
    {
        DetectInteractable();

        if (Input.GetKeyDown(KeyCode.E))
        {
            InteractCurrent();
        }
    }

    private void DetectInteractable()
    {
        Transform point = interactionPoint != null
            ? interactionPoint
            : transform;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            point.position,
            interactionRadius
        );

        InteractableObject nearest = null;
        SceneTransitionDoor nearestDoor = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            InteractableObject target =
                hit.GetComponent<InteractableObject>();

            if (target == null)
                target = hit.GetComponentInParent<InteractableObject>();

            SceneTransitionDoor door =
                hit.GetComponent<SceneTransitionDoor>();

            if (door == null)
                door = hit.GetComponentInParent<SceneTransitionDoor>();

            if (door != null && !door.IsPlayerInside)
                door = null;

            if (target == null && door == null)
                continue;

            float distance = Vector2.Distance(
                point.position,
                hit.ClosestPoint(point.position)
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = target;
                nearestDoor = door;
            }
        }

        currentTarget = nearest;
        currentDoor = nearestDoor;

        bool hasTarget =
            currentTarget != null || currentDoor != null;

        if (interactionButton != null &&
            interactionButton.activeSelf != hasTarget)
        {
            interactionButton.SetActive(hasTarget);
        }
    }

    public void InteractCurrent()
    {
        if (currentDoor != null)
        {
            currentDoor.Interact();
            return;
        }

        if (currentTarget == null)
        {
            Debug.LogWarning("Tidak ada target interaksi!");
            return;
        }

        currentTarget.Interact();
    }

    private void OnDrawGizmosSelected()
    {
        Transform point = interactionPoint != null
            ? interactionPoint
            : transform;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            point.position,
            interactionRadius
        );
    }
}
