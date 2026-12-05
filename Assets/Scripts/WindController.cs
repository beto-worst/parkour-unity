using UnityEngine;

/// <summary>
/// Viento global con ráfagas. Lo usan la vegetación (WindSway) y las hojas que caen (WindZone).
/// </summary>
public class WindController : MonoBehaviour
{
    public WindZone windZone;
    [Range(0f, 1f)] public float baseStrength = 0.45f;
    [Range(0f, 1f)] public float gustStrength = 0.55f;
    public float gustFrequency = 0.12f;      // qué tan seguido llegan ráfagas
    public float baseDirection = 35f;        // grados (0 = hacia +Z)
    public float directionWander = 25f;      // cuánto cambia la dirección con el tiempo

    /// <summary>Fuerza actual del viento (0..1 aprox).</summary>
    public static float Strength { get; private set; } = 0.5f;
    /// <summary>Dirección actual del viento (horizontal).</summary>
    public static Vector3 Direction { get; private set; } = Vector3.forward;
    /// <summary>Viento extra que agrega el clima (lluvia / tormenta).</summary>
    public static float ExtraStrength;

    void Update()
    {
        float t = Time.time;
        float gust = Mathf.PerlinNoise(t * gustFrequency, 0.37f);
        gust = Mathf.SmoothStep(0f, 1f, gust * gust * 1.6f);
        Strength = baseStrength + ExtraStrength + (gustStrength + ExtraStrength * 0.5f) * gust;

        float yaw = baseDirection + (Mathf.PerlinNoise(t * 0.03f, 5.1f) - 0.5f) * 2f * directionWander;
        Direction = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        if (windZone != null)
        {
            windZone.transform.rotation = Quaternion.LookRotation(Direction);
            windZone.windMain = Strength * 1.4f;
            windZone.windTurbulence = 0.3f + Strength * 0.7f;
            windZone.windPulseMagnitude = 0.4f;
            windZone.windPulseFrequency = 0.2f;
        }
    }
}
