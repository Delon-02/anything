
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target Player")]
    [SerializeField] private Transform target;
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Batas Seluruh Map")]
    [SerializeField] private BoxCollider2D mapBoundary;

    [Header("Anti Getar")]
    [SerializeField] private bool snapToPixelGrid = true;
    [SerializeField] private float pixelsPerUnit = 32f;

    private Camera cam;
    private Vector3 smoothPosition;
    private Vector3 velocity;

    private void Awake()
    {
        cam = GetComponent<Camera>();

        // Posisi awal kamera.
        transform.position = new Vector3(0f, 0f, -10f);

        smoothPosition = transform.position;
    }

    private void LateUpdate()
    {
        // Mencari Player secara otomatis.
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");

            if (player != null)
            {
                target = player.transform;
            }
            else
            {
                return;
            }
        }

        // Posisi kamera mengikuti Player.
        Vector3 desired = new Vector3(
            target.position.x,
            target.position.y,
            -10f
        );

        // Batasi hanya berdasarkan batas luar map.
        desired = ClampToMapBoundary(desired);

        // Gerakan kamera halus.
        smoothPosition = Vector3.SmoothDamp(
            smoothPosition,
            desired,
            ref velocity,
            smoothTime
        );

        Vector3 finalPos = smoothPosition;

        // Pixel snapping.
        if (snapToPixelGrid)
        {
            finalPos.x = Mathf.Round(finalPos.x * pixelsPerUnit) / pixelsPerUnit;
            finalPos.y = Mathf.Round(finalPos.y * pixelsPerUnit) / pixelsPerUnit;
        }

        finalPos.z = -10f;

        transform.position = finalPos;
    }

    private Vector3 ClampToMapBoundary(Vector3 pos)
    {
        // Jika batas map belum dipasang, kamera tetap mengikuti Player.
        if (mapBoundary == null)
        {
            return pos;
        }

        Bounds bounds = mapBoundary.bounds;

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float minX = bounds.min.x + halfWidth;
        float maxX = bounds.max.x - halfWidth;

        float minY = bounds.min.y + halfHeight;
        float maxY = bounds.max.y - halfHeight;

        // Batas kiri dan kanan.
        pos.x = minX > maxX
            ? bounds.center.x
            : Mathf.Clamp(pos.x, minX, maxX);

        // Batas bawah dan atas.
        pos.y = minY > maxY
            ? bounds.center.y
            : Mathf.Clamp(pos.y, minY, maxY);

        return pos;
    }
}
