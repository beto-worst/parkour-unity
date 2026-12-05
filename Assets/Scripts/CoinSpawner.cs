using UnityEngine;

/// <summary>
/// Scatters coins at start and periodically spawns more on random walkable surfaces.
/// </summary>
public class CoinSpawner : MonoBehaviour
{
    public GameObject coinPrefab;
    public int initialCoins = 18;
    public int maxCoins = 26;
    public float minInterval = 4f;
    public float maxInterval = 9f;
    [Tooltip("Esquina mínima (X, Z) del área donde aparecen.")]
    public Vector2 spawnAreaMin = new Vector2(-18f, -18f);
    [Tooltip("Esquina máxima (X, Z) del área donde aparecen.")]
    public Vector2 spawnAreaMax = new Vector2(38f, 18f);
    public float coinHeightAboveGround = 0.7f;

    float nextSpawnTime;

    void Start()
    {
        for (int i = 0; i < initialCoins; i++)
            TrySpawnCoin();
        nextSpawnTime = Time.time + Random.Range(minInterval, maxInterval);
    }

    void Update()
    {
        if (Time.time < nextSpawnTime) return;
        nextSpawnTime = Time.time + Random.Range(minInterval, maxInterval);

        if (FindObjectsByType<Coin>().Length < maxCoins)
            TrySpawnCoin();
    }

    void TrySpawnCoin()
    {
        if (coinPrefab == null) return;

        for (int attempt = 0; attempt < 12; attempt++)
        {
            Vector3 candidate = new Vector3(
                Random.Range(spawnAreaMin.x, spawnAreaMax.x),
                15f,
                Random.Range(spawnAreaMin.y, spawnAreaMax.y));

            // Drop onto whatever surface is below — floors, obstacles, or platforms.
            if (Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore)
                && hit.normal.y > 0.9f
                && hit.collider.GetComponentInParent<MovingPlatform>() == null)
            {
                Instantiate(coinPrefab, hit.point + Vector3.up * coinHeightAboveGround, Quaternion.identity);
                return;
            }
        }
    }
}
