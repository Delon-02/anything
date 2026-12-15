
using UnityEngine;

public class PreparationUIManager : MonoBehaviour
{
    public static PreparationUIManager Instance { get; private set; }

    [Header("Preparation UI")]
    [SerializeField] private GameObject preparationPanel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (preparationPanel != null)
            preparationPanel.SetActive(false);
    }

    public void OpenPanel()
    {
        if (preparationPanel == null)
        {
            Debug.LogError("PreparationPanel belum dipasang!");
            return;
        }

        preparationPanel.SetActive(true);

        Debug.Log("PreparationPanel dibuka!");
    }

    public void ClosePanel()
    {
        if (preparationPanel != null)
            preparationPanel.SetActive(false);
    }
}
