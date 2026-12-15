using UnityEngine;
using UnityEngine.SceneManagement;

public class BakeryDoor : Interactable
{
    [SerializeField] private string targetSpawnPoint;
    [SerializeField] private string targetScene;

    private bool isLoading;

    public override string InteractionName
    {
        get { return "Masuk " + targetScene; }
    }

    public override void Interact(PlayerInventory inventory)
    {
        if (isLoading)
            return;

        if (string.IsNullOrEmpty(targetScene))
        {
            Debug.LogError("Target Scene belum diisi!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError(
                "Scene tidak ditemukan di Build Settings: " +
                targetScene
            );
            return;
        }

        isLoading = true;
        SceneSpawnManager.NextSpawnPoint = targetSpawnPoint;
        SceneManager.LoadScene(targetScene);
    }
}