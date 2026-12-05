using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Cada 30 segundos aparece una curación en un lugar al azar del mapa (sobre el piso).
/// </summary>
public class HealthPickupSpawner : MonoBehaviour
{
    public GameObject pickupPrefab;
    public float interval = 30f;
    public int maxPickups = 3;          // no se acumulan más de estas
    public float heightAboveGround = 0.8f;
    public Vector2 spawnAreaMin = new Vector2(-18f, -18f);
    public Vector2 spawnAreaMax = new Vector2(38f, 18f);

    float nextSpawnTime;

    void Start()
    {
        nextSpawnTime = Time.time + interval;
    }

    void Update()
    {
        if (pickupPrefab == null || Time.time < nextSpawnTime) return;
        nextSpawnTime = Time.time + interval;

        if (FindObjectsByType<HealthPickup>().Length >= maxPickups) return;
        TrySpawn();
    }

    void TrySpawn()
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(spawnAreaMin.x, spawnAreaMax.x),
                10f,
                Random.Range(spawnAreaMin.y, spawnAreaMax.y));

            if (!Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore))
                continue;
            if (hit.normal.y < 0.9f || hit.point.y > 0.5f) continue; // solo en el piso
            if (!NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, 1f, NavMesh.AllAreas)) continue; // lugar alcanzable

            Vector3 pos = navHit.position + Vector3.up * heightAboveGround;
            Instantiate(pickupPrefab, pos, Quaternion.identity);
            VFX.HealBurst(pos);
            return;
        }
    }
}
