using UnityEngine;

/// <summary>
/// Niebla reactiva (equivale a Exponential Height Fog + Blueprint con Get Player Location):
/// - Mientras más cerca está el jugador del centro de la zona, más densa se pone la niebla de toda la escena.
/// - Dentro de la zona hay neblina de piso (partículas) que se aparta cuando el jugador o los zombies caminan por ella.
/// - Eventos del nivel (como explosiones) la espesan por unos segundos (Pulse).
/// </summary>
public class ReactiveFog : MonoBehaviour
{
    public float radius = 13f;           // empieza a notarse aquí
    public float innerRadius = 4f;       // densidad máxima aquí
    public float maxFogBoost = 5f;       // multiplica la densidad normal de la niebla
    public float response = 1.2f;        // qué tan rápido cambia

    [Header("Neblina de piso")]
    public ParticleSystem groundMist;
    public float mistRateOutside = 5f;
    public float mistRateInside = 14f;

    static float pulse;
    static Transform player;

    float boost = 1f;

    /// <summary>Espesa la niebla un momento (lo usan las explosiones).</summary>
    public static void Pulse(float amount) => pulse = Mathf.Max(pulse, amount);

    void OnDisable() => DayNightCycle.FogBoost = 1f;

    void Update()
    {
        if (player == null)
        {
            PlayerController pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
        }

        float proximity = 0f;
        if (player != null)
        {
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            proximity = 1f - Mathf.Clamp01((d.magnitude - innerRadius) / Mathf.Max(0.01f, radius - innerRadius));
        }

        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 0.25f);
        float target = Mathf.Lerp(1f, maxFogBoost, proximity * proximity) * (1f + pulse * 2f);
        boost = Mathf.Lerp(boost, target, 1f - Mathf.Exp(-response * Time.deltaTime));
        DayNightCycle.FogBoost = boost;

        if (groundMist != null)
        {
            var emission = groundMist.emission;
            emission.rateOverTime = Mathf.Lerp(mistRateOutside, mistRateInside, proximity);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.7f, 0.75f, 0.85f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
        Gizmos.color = new Color(0.9f, 0.9f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, innerRadius);
    }
}
