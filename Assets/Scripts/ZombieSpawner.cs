using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Occasionally spawns zombies at random map-edge points, away from the player.
/// </summary>
public class ZombieSpawner : MonoBehaviour
{
    public GameObject zombiePrefab;
    public float minInterval = 7f;
    public float maxInterval = 14f;
    public int maxZombies = 8;
    public int initialZombies = 3;   // zombies que ya están patrullando al empezar
    [Tooltip("Esquina mínima (X, Z) del área donde aparecen.")]
    public Vector2 spawnAreaMin = new Vector2(-18f, -18f);
    [Tooltip("Esquina máxima (X, Z) del área donde aparecen.")]
    public Vector2 spawnAreaMax = new Vector2(38f, 18f);
    public float minDistanceFromPlayer = 10f;

    float nextSpawnTime;
    Transform player;

    void Start()
    {
        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;
        nextSpawnTime = Time.time + Random.Range(minInterval, maxInterval);

        for (int i = 0; i < initialZombies; i++)
            TrySpawnZombie();
    }

    void Update()
    {
        if (zombiePrefab == null || Time.time < nextSpawnTime)
            return;

        nextSpawnTime = Time.time + Random.Range(minInterval, maxInterval);

        if (FindObjectsByType<Zombie>().Length >= maxZombies)
            return;

        TrySpawnZombie();
    }

    void TrySpawnZombie()
    {
        if (zombiePrefab == null) return;

        for (int attempt = 0; attempt < 15; attempt++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(spawnAreaMin.x, spawnAreaMax.x),
                8f,
                Random.Range(spawnAreaMin.y, spawnAreaMax.y));

            if (player != null &&
                Vector3.Distance(new Vector3(candidate.x, player.position.y, candidate.z), player.position) < minDistanceFromPlayer)
                continue;

            if (!Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore)
                || hit.normal.y < 0.9f)
                continue;

            // Solo en el piso y sobre el NavMesh (no arriba de cajas ni plataformas).
            if (hit.point.y > 0.5f) continue;
            if (!NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, 1f, NavMesh.AllAreas)) continue;

            Instantiate(zombiePrefab, navHit.position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            return;
        }
    }
}
