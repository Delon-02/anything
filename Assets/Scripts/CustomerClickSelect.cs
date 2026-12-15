using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Collider2D))]
public class CustomerClickSelect : MonoBehaviour
{
    private CustomerQueueManager queueManager;

    private void Awake()
    {
        queueManager = FindObjectOfType<CustomerQueueManager>();
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (queueManager == null) queueManager = FindObjectOfType<CustomerQueueManager>();
        if (queueManager != null) queueManager.SelectCustomer(gameObject);
    }
}
