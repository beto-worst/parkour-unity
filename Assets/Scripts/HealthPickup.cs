using UnityEngine;

/// <summary>
/// Botiquín de curación. Gira y flota; al tocarlo te cura y el borde de la pantalla se pone verde.
/// </summary>
public class HealthPickup : MonoBehaviour
{
    public float healAmount = 35f;
    public float spinSpeed = 90f;
    public float bobAmplitude = 0.2f;
    public float bobFrequency = 2f;
    [Tooltip("Desaparece solo si nadie lo agarra en este tiempo (0 = nunca).")]
    public float lifetime = 0f;

    Vector3 basePosition;

    void Start()
    {
        basePosition = transform.position;
        if (lifetime > 0f) Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * bobFrequency) * bobAmplitude);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null || health.IsDead) return;

        health.Heal(healAmount);
        ScreenFX.Heal();
        VFX.HealBurst(transform.position);
        Destroy(gameObject);
    }
}
