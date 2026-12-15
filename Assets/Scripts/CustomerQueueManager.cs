using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CustomerDifficulty { Easy, Hard, RushHour }

public class CustomerQueueManager : MonoBehaviour
{
    [Header("Queue References")]
    [SerializeField] private Transform[] queueSlots;
    [SerializeField] private Transform exitPoint;
    [SerializeField] private Transform activeCustomersRoot;

    [Header("Movement")]
    [SerializeField] private float queueMoveSpeed = 2f;
    [SerializeField] private float exitMoveSpeed = 2.5f;

    [Header("Capacity")]
    [SerializeField, Min(1)] private int maxCustomers = 5;

    [Header("Difficulty")]
    [SerializeField] private CustomerDifficulty difficulty = CustomerDifficulty.Easy;
    [SerializeField, Range(1, 5)] private int playerStar = 1;

    [Header("Customer Waiting Time")]
    [SerializeField] private float easyWaitingTime = 45f;
    [SerializeField] private float hardWaitingTime = 25f;
    [SerializeField] private float rushHourWaitingTime = 15f;

    private readonly List<GameObject> customers = new List<GameObject>();
    private readonly HashSet<GameObject> exitingCustomers = new HashSet<GameObject>();
    private readonly Dictionary<GameObject, float> remainingTimes = new Dictionary<GameObject, float>();
    private readonly HashSet<GameObject> waitingCustomers = new HashSet<GameObject>();
    private bool isClosing;
    private GameObject selectedCustomer;

    public event Action<GameObject> OnActiveCustomerChanged;
    public event Action<GameObject> OnCustomerTimedOut;
    public event Action OnQueueEmpty;
    public event Action OnCustomerListChanged;

    public GameObject ActiveCustomer => selectedCustomer;
    public GameObject SelectedCustomer => selectedCustomer;
    public int CustomerCount => customers.Count;
    public bool IsClosing => isClosing;
    public bool IsQueueFull => customers.Count >= EffectiveCapacity;
    public bool CanAcceptCustomer => !isClosing && !IsQueueFull;
    public CustomerDifficulty CurrentDifficulty => difficulty;
    private int EffectiveCapacity => Mathf.Max(1, Mathf.Min(maxCustomers, queueSlots == null || queueSlots.Length == 0 ? maxCustomers : queueSlots.Length));

    public float CurrentWaitingTime
    {
        get
        {
            switch (difficulty)
            {
                case CustomerDifficulty.Hard: return hardWaitingTime;
                case CustomerDifficulty.RushHour: return rushHourWaitingTime;
                default: return easyWaitingTime;
            }
        }
    }

    private void Start() { RefreshQueue(); }

    private void Update()
    {
        if (remainingTimes.Count == 0) return;
        List<GameObject> timedOut = null;
        var keys = new List<GameObject>(remainingTimes.Keys);
        foreach (GameObject customer in keys)
        {
            if (customer == null || exitingCustomers.Contains(customer) || !customers.Contains(customer))
            {
                remainingTimes.Remove(customer);
                continue;
            }
        // Timer hanya berjalan jika NPC sudah diam.
        CustomerMovement movement = customer.GetComponent<CustomerMovement>();

        if (movement == null || movement.IsMoving)
            continue;

        // Mulai menghitung waktu setelah NPC berhenti.
        waitingCustomers.Add(customer);

        float time = remainingTimes[customer] - Time.deltaTime;
        remainingTimes[customer] = Mathf.Max(0f, time);
            if (time <= 0f)
            {
                if (timedOut == null) timedOut = new List<GameObject>();
                timedOut.Add(customer);
            }
        }
        if (timedOut != null)
        {
            foreach (GameObject customer in timedOut)
            {
                remainingTimes.Remove(customer);
                OnCustomerTimedOut?.Invoke(customer);
                BeginCustomerExit(customer);
            }
        }
    }

    public bool SetDifficulty(CustomerDifficulty newDifficulty)
    {
        if (customers.Count > 0 || isClosing) return false;
        if (playerStar >= 5 && newDifficulty != CustomerDifficulty.RushHour) return false;
        if (playerStar >= 3 && newDifficulty == CustomerDifficulty.Easy) return false;
        difficulty = newDifficulty;
        return true;
    }

    public void SetPlayerStar(int star)
    {
        if (customers.Count > 0 || isClosing) return;
        playerStar = Mathf.Clamp(star, 1, 5);
        if (playerStar >= 5) difficulty = CustomerDifficulty.RushHour;
        else if (playerStar >= 3 && difficulty == CustomerDifficulty.Easy) difficulty = CustomerDifficulty.Hard;
    }

    public bool RegisterCustomer(GameObject customer)
    {
        if (customer == null || !CanAcceptCustomer || customers.Contains(customer)) return false;
        CustomerMovement movement = customer.GetComponent<CustomerMovement>();
        if (movement == null)
        {
            Debug.LogError("CustomerMovement tidak ditemukan pada prefab Customer.", customer);
            return false;
        }
        if (activeCustomersRoot != null) customer.transform.SetParent(activeCustomersRoot, true);
        customers.Add(customer);
        remainingTimes[customer] = CurrentWaitingTime;
        waitingCustomers.Remove(customer);
        if (selectedCustomer == null) SelectCustomer(customer);
        RefreshQueue();
        OnCustomerListChanged?.Invoke();
        return true;
    }

    public bool SelectCustomer(GameObject customer)
    {
        if (customer == null || !customers.Contains(customer) || exitingCustomers.Contains(customer)) return false;
        selectedCustomer = customer;
        OnActiveCustomerChanged?.Invoke(selectedCustomer);
        return true;
    }

    public IReadOnlyList<GameObject> GetCustomers() => customers.AsReadOnly();

    public float GetRemainingTime(GameObject customer)
    {
        return customer != null && remainingTimes.TryGetValue(customer, out float value) ? value : 0f;
    }

    public void CompleteService(GameObject customer)
    {
        if (customer == null || !customers.Contains(customer) || exitingCustomers.Contains(customer)) return;
        BeginCustomerExit(customer);
    }

    private void BeginCustomerExit(GameObject customer)
    {
        if (customer == null || !customers.Contains(customer) || !exitingCustomers.Add(customer)) return;
        remainingTimes.Remove(customer);
        waitingCustomers.Remove(customer);
        if (selectedCustomer == customer) selectedCustomer = null;
        CustomerMovement movement = customer.GetComponent<CustomerMovement>();
        if (movement == null || exitPoint == null) { FinishCustomerExit(customer); return; }
        movement.SetMoveSpeed(exitMoveSpeed);
        movement.MoveTo(exitPoint.position, () => FinishCustomerExit(customer));
        OnActiveCustomerChanged?.Invoke(selectedCustomer);
    }

    private void FinishCustomerExit(GameObject customer)
    {
        if (customer == null) return;
        customers.Remove(customer);
        exitingCustomers.Remove(customer);
        remainingTimes.Remove(customer);
        Destroy(customer);
        if (selectedCustomer == null) SelectNextAvailableCustomer();
        RefreshQueue();
        OnCustomerListChanged?.Invoke();
        if (customers.Count == 0) OnQueueEmpty?.Invoke();
    }

    private void SelectNextAvailableCustomer()
    {
        foreach (GameObject candidate in customers)
            if (candidate != null && !exitingCustomers.Contains(candidate)) { SelectCustomer(candidate); return; }
        selectedCustomer = null;
        OnActiveCustomerChanged?.Invoke(null);
    }

    public void RefreshQueue()
    {
        if (queueSlots == null) return;
        int slot = 0;
        foreach (GameObject customer in customers)
        {
            if (customer == null || exitingCustomers.Contains(customer)) continue;
            if (slot >= queueSlots.Length) break;
            CustomerMovement movement = customer.GetComponent<CustomerMovement>();
            if (movement != null && queueSlots[slot] != null)
            {
                movement.SetMoveSpeed(queueMoveSpeed);
                movement.MoveTo(queueSlots[slot].position);
            }
            slot++;
        }
    }

    public void StopNewCustomers() { isClosing = true; }

    public void CloseQueue()
    {
        if (isClosing && customers.Count == 0) return;
        isClosing = true;
        StopAllCoroutines();
        remainingTimes.Clear();
        StartCoroutine(CloseQueueRoutine());
    }

    private IEnumerator CloseQueueRoutine()
    {
        while (customers.Count > 0)
        {
            GameObject customer = customers[customers.Count - 1];
            if (customer == null) { customers.RemoveAt(customers.Count - 1); continue; }
            exitingCustomers.Add(customer);
            CustomerMovement movement = customer.GetComponent<CustomerMovement>();
            if (movement != null && exitPoint != null)
            {
                bool done = false;
                movement.SetMoveSpeed(exitMoveSpeed);
                movement.MoveTo(exitPoint.position, () => done = true);
                yield return new WaitUntil(() => done || customer == null);
            }
            customers.Remove(customer);
            exitingCustomers.Remove(customer);
            if (customer != null) Destroy(customer);
        }
        selectedCustomer = null;
        OnActiveCustomerChanged?.Invoke(null);
        OnCustomerListChanged?.Invoke();
        OnQueueEmpty?.Invoke();
    }
}
