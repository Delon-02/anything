
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class BakeryEntrance : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private string targetScene = "Bakery";
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("UI")]
    [SerializeField] private GameObject InteractionPrompt;

    private bool playerInside;

    private void Start()
    {
        if (InteractionPrompt != null)
        {
            InteractionPrompt.SetActive(false);
        }
    }

    private void Update()
    {
        if (!playerInside)
            return;

        if (Input.GetKeyDown(interactKey))
        {
            EnterBakery();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = true;

        if (InteractionPrompt != null)
        {
            InteractionPrompt.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = false;

        if (InteractionPrompt != null)
        {
            InteractionPrompt.SetActive(false);
        }
    }

    private void EnterBakery()
    {
        Debug.Log("Memasuki Scene Bakery...");

        SceneManager.LoadScene(targetScene);
    }
}
