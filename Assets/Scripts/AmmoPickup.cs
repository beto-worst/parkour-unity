using UnityEngine;

/// <summary>Caja de balas que sueltan algunas cajas al romperse.</summary>
public class AmmoPickup : MonoBehaviour
{
    public int amount = 12;
    public float spinSpeed = 120f;
    public float lifetime = 30f;

    Vector3 basePosition;

    void Start()
    {
        basePosition = transform.position;
        if (lifetime > 0f) Destroy(gameObject, lifetime);
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        transform.position = basePosition + Vector3.up * (Mathf.Sin(Time.time * 3f) * 0.15f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerGun gun = other.GetComponentInParent<PlayerGun>();
        if (gun == null) return;
        if (gun.AddAmmo(amount) <= 0) return; // ya tiene el máximo: se queda en el piso
        VFX.AmmoBurst(transform.position);
        Destroy(gameObject);
    }
}
