
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ScenePlayerPosition
{
    private const string PREFIX = "PLAYER_POSITION_";

    private static bool initialized;

    // Membersihkan posisi lama saat game baru dimulai.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // Bersihkan data dari sesi game sebelumnya.
        ClearPosition("Bakery");
        ClearPosition("House");
        ClearPosition("Outside");

        // Pastikan event hanya terdaftar satu kali.
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        initialized = true;

        Debug.Log("[POSITION SYSTEM] Initialized.");
    }

    private static string GetKey(string sceneName, string axis)
    {
        return PREFIX + sceneName + "_" + axis;
    }

    private static void ClearPosition(string sceneName)
    {
        PlayerPrefs.DeleteKey(GetKey(sceneName, "X"));
        PlayerPrefs.DeleteKey(GetKey(sceneName, "Y"));
        PlayerPrefs.DeleteKey(GetKey(sceneName, "Z"));
        PlayerPrefs.DeleteKey(GetKey(sceneName, "SAVED"));
    }

    // Menyimpan posisi dan berpindah scene.
    public static void LoadScene(
        string targetScene,
        Transform player)
    {
        if (!initialized)
        {
            Initialize();
        }

        if (player == null)
        {
            Debug.LogError("[SAVE ERROR] Player tidak ditemukan!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError(
                "[SAVE ERROR] Scene tidak ditemukan: " + targetScene
            );
            return;
        }

        string currentScene =
            SceneManager.GetActiveScene().name;

        Vector3 position = player.position;

        PlayerPrefs.SetFloat(GetKey(currentScene, "X"), position.x);
        PlayerPrefs.SetFloat(GetKey(currentScene, "Y"), position.y);
        PlayerPrefs.SetFloat(GetKey(currentScene, "Z"), position.z);

        PlayerPrefs.SetInt(GetKey(currentScene, "SAVED"), 1);

        PlayerPrefs.Save();

        Debug.Log(
            "[POSITION SAVED] " + currentScene +
            " = " + position
        );

        // Periksa apakah posisi scene tujuan tersedia.
        bool found =
            PlayerPrefs.GetInt(GetKey(targetScene, "SAVED"), 0) == 1;

        if (found)
        {
            Vector3 savedPosition = new Vector3(
                PlayerPrefs.GetFloat(GetKey(targetScene, "X")),
                PlayerPrefs.GetFloat(GetKey(targetScene, "Y")),
                PlayerPrefs.GetFloat(GetKey(targetScene, "Z"))
            );

            Debug.Log(
                "[POSITION FOUND] " + targetScene +
                " = " + savedPosition
            );
        }
        else
        {
            Debug.Log(
                "[NO SAVED POSITION] " + targetScene
            );
        }

        Debug.Log("[LOADING SCENE] " + targetScene);

        SceneManager.LoadScene(targetScene);
    }

    // Dipanggil setelah scene selesai dimuat.
    private static void OnSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        string sceneName = scene.name;

        Debug.Log(
            "[SCENE LOADED] " + sceneName
        );

        bool found =
            PlayerPrefs.GetInt(GetKey(sceneName, "SAVED"), 0) == 1;

        if (!found)
        {
            Debug.Log(
                "[RESTORE SKIPPED] Belum ada posisi untuk " +
                sceneName
            );

            return;
        }

        Vector3 targetPosition = new Vector3(
            PlayerPrefs.GetFloat(GetKey(sceneName, "X")),
            PlayerPrefs.GetFloat(GetKey(sceneName, "Y")),
            PlayerPrefs.GetFloat(GetKey(sceneName, "Z"))
        );

        GameObject player =
            GameObject.FindGameObjectWithTag("Player");

        if (player == null)
        {
            Debug.LogError(
                "[RESTORE ERROR] Player tidak ditemukan di " +
                sceneName
            );

            return;
        }

        ScenePositionRestorer restorer =
            player.GetComponent<ScenePositionRestorer>();

        if (restorer == null)
        {
            restorer =
                player.AddComponent<ScenePositionRestorer>();
        }

        Debug.Log(
            "[RESTORE REQUESTED] " + sceneName +
            " = " + targetPosition
        );

        restorer.RestorePosition(targetPosition);
    }
}
