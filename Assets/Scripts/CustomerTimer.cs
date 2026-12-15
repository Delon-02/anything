
using UnityEngine;
using UnityEngine.UI;

public class CustomerTimer : MonoBehaviour
{
    [SerializeField] private Slider timerBar;
    [SerializeField] private CustomerQueueManager queueManager;

    private GameObject customer;
    private float maxWaitingTime = 1f;

    private void Awake()
    {
        if (queueManager == null)
            queueManager = FindObjectOfType<CustomerQueueManager>();

        customer = transform.root.gameObject;
    }

    private void Update()
    {
        if (timerBar == null || queueManager == null || customer == null)
            return;

        float remaining = queueManager.GetRemainingTime(customer);

        if (maxWaitingTime <= 0f)
            return;

        timerBar.value = Mathf.Clamp01(remaining / maxWaitingTime);
    }

    public void Initialize(float waitingTime)
    {
        maxWaitingTime = Mathf.Max(0.01f, waitingTime);

        if (timerBar != null)
            timerBar.value = 1f;
    }
}
