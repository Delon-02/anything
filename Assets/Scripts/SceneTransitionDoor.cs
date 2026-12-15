
using UnityEngine;
using TMPro;

[RequireComponent(typeof(BoxCollider2D))]
public class SceneTransitionDoor : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string targetSceneName;

    [Header("Interaction")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("UI References")]
    [SerializeField] private GameObject interactionPrompt;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject interactButton;

    [Header("Prompt Message")]
    [SerializeField] private string message = "Press E to Enter";

    private bool playerInside;
    private bool isTransitioning;
    private Transform playerTransform;

    // Tambahan: dibaca oleh PlayerInteraction.
    public bool IsPlayerInside
    {
        get { return playerInside; }
    }

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        if (interactButton != null)
            interactButton.SetActive(false);
    }

    private void Update()
    {
        if (!playerInside || isTransitioning)
            return;

        if (Input.GetKeyDown(interactKey))
        {
            Interact();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = true;

        playerTransform = other.attachedRigidbody != null
            ? other.attachedRigidbody.transform
            : other.transform;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(true);

        if (interactButton != null)
            interactButton.SetActive(true);

        if (promptText != null)
            promptText.text = message;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = false;
        playerTransform = null;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        if (interactButton != null)
            interactButton.SetActive(false);
    }

    public void Interact()
    {
        if (!playerInside || isTransitioning)
            return;

        EnterScene();
    }

    private void EnterScene()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError("Target Scene belum diisi!");
            return;
        }

        if (playerTransform == null)
        {
            Debug.LogError("Player Transform tidak ditemukan!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetSceneName))
        {
            Debug.LogError("Scene tidak ditemukan: " + targetSceneName);
            return;
        }

        isTransitioning = true;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        if (interactButton != null)
            interactButton.SetActive(false);

        ScenePlayerPosition.LoadScene(
            targetSceneName,
            playerTransform
        );
    }
}
