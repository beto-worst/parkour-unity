using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Simple orbit-follow third-person camera with basic wall collision.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 5.5f;
    public Vector3 targetOffset = new Vector3(0f, 1.6f, 0f);
    public float mouseSensitivity = 0.12f;
    public float minPitch = -30f;
    public float maxPitch = 70f;
    public float collisionRadius = 0.25f;
    public float shoulderOffset = 0.7f;

    float yaw;
    float pitch = 18f;

    static float shake;

    /// <summary>Sacude la cámara (explosiones). amount ~0..1.</summary>
    public static void Shake(float amount) => shake = Mathf.Max(shake, amount);

    void Start()
    {
        if (target != null)
            yaw = target.eulerAngles.y;
    }

    void LateUpdate()
    {
        if (target == null) return;

        bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        if (playing && Mouse.current != null)
        {
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * mouseSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        // Cámara sobre el hombro derecho para que la mira no quede tapada por el jugador.
        Vector3 focus = target.position + targetOffset + rotation * Vector3.right * shoulderOffset;
        Vector3 desired = focus - rotation * Vector3.forward * distance;

        // Pull the camera in if something is between it and the player.
        Vector3 toCamera = desired - focus;
        if (Physics.SphereCast(focus, collisionRadius, toCamera.normalized, out RaycastHit hit,
                toCamera.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(target))
                desired = focus + toCamera.normalized * Mathf.Max(hit.distance - 0.1f, 0.5f);
        }

        if (shake > 0f)
        {
            desired += Random.insideUnitSphere * shake * 0.35f;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 2.5f);
        }

        transform.SetPositionAndRotation(desired, rotation);
    }
}
