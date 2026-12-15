using UnityEngine;

public class SceneSpawnManager : MonoBehaviour
{
    public static string NextSpawnPoint = "";

    [SerializeField] private string spawnPointID;

    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");

        if (player == null)
            return;

        if (spawnPointID != NextSpawnPoint)
            return;

        player.transform.position = transform.position;

        NextSpawnPoint = "";
    }
}