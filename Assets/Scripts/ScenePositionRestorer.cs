
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class ScenePositionRestorer : MonoBehaviour
{
    private Rigidbody2D rb;
    private PlayerController playerController;

    private bool restoring;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerController = GetComponent<PlayerController>();
    }

    public void RestorePosition(Vector3 targetPosition)
    {
        if (restoring)
            return;

        StartCoroutine(
            RestoreAfterInitialization(targetPosition)
        );
    }

    private IEnumerator RestoreAfterInitialization(
        Vector3 targetPosition)
    {
        restoring = true;

        // Hentikan movement sementara.
        bool controllerWasEnabled =
            playerController != null &&
            playerController.enabled;

        if (playerController != null)
        {
            playerController.enabled = false;
        }

        // Tunggu proses inisialisasi scene.
        yield return null;
        yield return null;
        yield return new WaitForFixedUpdate();

        Vector2 target = new Vector2(
            targetPosition.x,
            targetPosition.y
        );

        // Hentikan seluruh kecepatan Rigidbody.
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;

        // Pulihkan posisi.
        rb.position = target;
        transform.position = targetPosition;

        Physics2D.SyncTransforms();

        Debug.Log(
            "[RESTORE CHECK] " + targetPosition +
            " | Rigidbody: " + rb.position
        );

        // Tunggu satu siklus fisika.
        yield return new WaitForFixedUpdate();

        // Pastikan posisi tetap benar.
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;

        rb.position = target;
        transform.position = targetPosition;

        Physics2D.SyncTransforms();

        Debug.Log(
            "[RESTORE FINAL] " + transform.position
        );

        // Aktifkan kembali movement.
        if (playerController != null)
        {
            playerController.enabled = controllerWasEnabled;
        }

        restoring = false;

        Destroy(this);
    }
}
