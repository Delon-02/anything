
using System.Collections;
using UnityEngine;

public class CustomerSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject customerPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private CustomerQueueManager queueManager;

    [Header("Spawn Settings")]
    [SerializeField] private float initialSpawnDelay = 2f;
    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private bool autoStart = true;

    private Coroutine spawnRoutine;
    private bool isSpawning;

    public bool IsSpawning => isSpawning;

    private void Start()
    {
        if (autoStart)
            StartSpawning();
    }

    public void StartSpawning()
    {
        if (isSpawning)
            return;

        if (customerPrefab == null ||
            spawnPoint == null ||
            queueManager == null)
        {
            Debug.LogError(
                "CustomerSpawner: Referensi belum lengkap!",
                this
            );

            return;
        }

        if (queueManager.IsClosing)
            return;

        isSpawning = true;

        spawnRoutine = StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        yield return new WaitForSeconds(initialSpawnDelay);

        while (isSpawning)
        {
            if (queueManager.IsClosing)
                break;

            if (!queueManager.IsQueueFull)
            {
                SpawnCustomer();
            }

            yield return new WaitForSeconds(spawnInterval);
        }

        isSpawning = false;
        spawnRoutine = null;
    }

    private void SpawnCustomer()
    {
        if (queueManager.IsQueueFull)
            return;

        GameObject customer = Instantiate(
            customerPrefab,
            spawnPoint.position,
            Quaternion.identity
        );

        bool registered =
            queueManager.RegisterCustomer(customer);

        if (!registered)
        {
            Destroy(customer);
            return;
        }

        Debug.Log("NPC berhasil dibuat dan masuk antrean.");
    }

    public void StopSpawning()
    {
        isSpawning = false;

        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }
}
