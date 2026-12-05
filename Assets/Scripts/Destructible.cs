using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Cualquier cosa que reciba daño de la pistola o de una explosión.</summary>
public interface IDamageable
{
    void TakeDamage(float amount, Vector3 point);
}

/// <summary>
/// Objeto destructible (cajas, barriles, puertas). Equivale al "Destructible Mesh" de Unreal:
/// - Damage Threshold: daño total necesario para romperlo.
/// - Al romperse se divide en fragmentos con física (Rigidbody) que salen volando.
/// - Debris Lifetime: los fragmentos se encogen y desaparecen después de un tiempo.
/// - Los barriles explosivos dañan a zombies, al jugador y a otros destructibles (reacción en cadena).
/// - Las cajas pueden soltar munición o curación.
/// </summary>
public class Destructible : MonoBehaviour, IDamageable
{
    public enum DebrisType { Wood, Metal }

    [Header("Daño")]
    [Tooltip("Daño necesario para romperlo (Damage Threshold).")]
    public float damageThreshold = 50f;
    public DebrisType debrisType = DebrisType.Wood;
    public int scoreOnBreak = 5;

    [Header("Fragmentos")]
    [Tooltip("En cuántos pedazos se divide en cada eje.")]
    public Vector3Int fragments = new Vector3Int(2, 2, 2);
    [Tooltip("Segundos que duran los pedazos antes de desaparecer (Debris Lifetime).")]
    public float debrisLifetime = 4f;
    public float breakForce = 4f;

    [Header("Explosión (barriles)")]
    public bool explosive;
    public float explosionRadius = 5.5f;
    public float explosionDamage = 80f;
    public float explosionForce = 8f;

    [Header("Botín")]
    public GameObject[] lootPrefabs;
    [Range(0f, 1f)] public float lootChance = 0.4f;

    public float Health { get; private set; }
    public bool IsBroken { get; private set; }

    static Collider playerCollider;

    MeshFilter meshFilter;
    Renderer mainRenderer;
    Vector3 baseScale;
    float punch;

    void Awake()
    {
        Health = damageThreshold;
        meshFilter = GetComponent<MeshFilter>();
        mainRenderer = GetComponent<Renderer>();
        baseScale = transform.localScale;
    }

    void Update()
    {
        // Pequeño "golpe" visual al recibir daño.
        if (punch <= 0f) return;
        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 6f);
        transform.localScale = baseScale * (1f + 0.07f * Mathf.Sin(punch * Mathf.PI));
    }

    public void TakeDamage(float amount, Vector3 point)
    {
        if (IsBroken) return;
        Health -= amount;
        punch = 1f;
        if (debrisType == DebrisType.Wood) VFX.WoodSplinters(point, 8);
        else VFX.MetalSparks(point);

        if (Health <= 0f) Break(point);
    }

    /// <summary>Daño con retraso (para que las explosiones en cadena se vean una tras otra).</summary>
    public void TakeDamageDelayed(float amount, Vector3 point, float delay)
    {
        if (!IsBroken) StartCoroutine(DelayedDamage(amount, point, delay));
    }

    IEnumerator DelayedDamage(float amount, Vector3 point, float delay)
    {
        yield return new WaitForSeconds(delay);
        TakeDamage(amount, point);
    }

    public void Break(Vector3 point)
    {
        if (IsBroken) return;
        IsBroken = true;

        SpawnFragments(point);
        if (debrisType == DebrisType.Wood) VFX.WoodSplinters(transform.position + Vector3.up * 0.4f, 35);
        else VFX.MetalSparks(transform.position + Vector3.up * 0.4f);

        if (explosive) Explode();
        DropLoot();
        if (scoreOnBreak > 0 && GameManager.Instance != null) GameManager.Instance.AddScore(scoreOnBreak);

        Destroy(gameObject); // como "Destroy Actor" en Blueprints
    }

    void SpawnFragments(Vector3 point)
    {
        if (meshFilter == null || meshFilter.sharedMesh == null || mainRenderer == null) return;

        if (playerCollider == null)
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) playerCollider = pc.GetComponent<Collider>();
        }

        Bounds b = meshFilter.sharedMesh.bounds;
        Vector3 count = new Vector3(Mathf.Max(1, fragments.x), Mathf.Max(1, fragments.y), Mathf.Max(1, fragments.z));
        Vector3 cell = new Vector3(b.size.x / count.x, b.size.y / count.y, b.size.z / count.z);
        Vector3 fragScale = Vector3.Scale(cell, transform.lossyScale) * 0.92f;
        Material mat = mainRenderer.sharedMaterial;
        float mass = Mathf.Clamp(fragScale.x * fragScale.y * fragScale.z * 400f, 0.2f, 8f);

        for (int x = 0; x < count.x; x++)
            for (int y = 0; y < count.y; y++)
                for (int z = 0; z < count.z; z++)
                {
                    Vector3 local = b.min + Vector3.Scale(cell, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));
                    Vector3 world = transform.TransformPoint(local);

                    GameObject f = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    f.name = "Debris";
                    f.transform.SetPositionAndRotation(world, transform.rotation);
                    f.transform.localScale = fragScale;
                    f.GetComponent<Renderer>().sharedMaterial = mat;

                    Rigidbody rb = f.AddComponent<Rigidbody>();
                    rb.mass = mass;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                    Vector3 dir = world - point;
                    dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.up;
                    rb.linearVelocity = dir * breakForce * Random.Range(0.6f, 1.2f) + Vector3.up * Random.Range(1f, 3f);
                    rb.angularVelocity = Random.insideUnitSphere * 8f;

                    // Los pedazos no estorban al jugador.
                    if (playerCollider != null) Physics.IgnoreCollision(f.GetComponent<Collider>(), playerCollider);

                    f.AddComponent<Debris>().lifetime = debrisLifetime + Random.Range(0f, 1f);
                }
    }

    void Explode()
    {
        Vector3 c = transform.position + Vector3.up * 0.5f;
        VFX.Explosion(c);
        Zombie.AlertNearby(c, 30f);
        ReactiveFog.Pulse(0.8f); // el humo espesa la niebla un momento

        var done = new HashSet<Object>();
        foreach (Collider col in Physics.OverlapSphere(c, explosionRadius, ~0, QueryTriggerInteraction.Ignore))
        {
            float dist = Vector3.Distance(c, col.ClosestPoint(c));
            float falloff = 1f - Mathf.Clamp01(dist / explosionRadius);
            float dmg = explosionDamage * (0.35f + 0.65f * falloff);

            Destructible d = col.GetComponentInParent<Destructible>();
            if (d != null)
            {
                if (d != this && done.Add(d)) d.TakeDamageDelayed(dmg * 1.5f, c, Random.Range(0.12f, 0.25f));
                continue;
            }

            ZombieHealth zombie = col.GetComponentInParent<ZombieHealth>();
            if (zombie != null && done.Add(zombie)) zombie.TakeDamage(dmg);

            PlayerHealth player = col.GetComponentInParent<PlayerHealth>();
            if (player != null && done.Add(player))
            {
                player.TakeDamage(dmg * 0.5f);
                ThirdPersonCamera.Shake(0.5f + falloff);
            }

            Rigidbody rb = col.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
                rb.AddExplosionForce(explosionForce, c, explosionRadius, 1f, ForceMode.Impulse);
        }

        // Sacudida de cámara según la distancia.
        Camera cam = Camera.main;
        if (cam != null)
        {
            float d = Vector3.Distance(cam.transform.position, c);
            ThirdPersonCamera.Shake(Mathf.Clamp01(1f - d / 30f) * 0.8f);
        }
    }

    void DropLoot()
    {
        if (lootPrefabs == null || lootPrefabs.Length == 0 || Random.value > lootChance) return;
        GameObject prefab = lootPrefabs[Random.Range(0, lootPrefabs.Length)];
        if (prefab != null) Instantiate(prefab, transform.position + Vector3.up * 0.7f, Quaternion.identity);
    }
}
