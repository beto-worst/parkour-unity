using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Farol de la calle. El DayNightCycle los prende de noche, uno por uno con un pequeño retraso.
/// Algunos parpadean para dar ambiente de pueblo abandonado.
/// </summary>
public class StreetLamp : MonoBehaviour
{
    static readonly List<StreetLamp> all = new List<StreetLamp>();

    public Light lampLight;
    public Renderer bulb;                 // foco que brilla
    public Color lightColor = new Color(1f, 0.82f, 0.55f);
    public float intensity = 8f;
    public float bulbGlow = 4f;
    public bool flicker;
    public float fadeSpeed = 3f;

    bool targetOn, currentOn;
    float switchTime;
    float level;
    float flickerSeed;
    MaterialPropertyBlock block;

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Awake()
    {
        block = new MaterialPropertyBlock();
        flickerSeed = Random.Range(0f, 100f);
        if (lampLight != null) lampLight.color = lightColor;
        ApplyLevel(0f);
    }

    /// <summary>Prende o apaga todos los faroles.</summary>
    public static void SetAll(bool on, bool instant)
    {
        foreach (StreetLamp lamp in all)
            lamp.SetOn(on, instant);
    }

    public void SetOn(bool on, bool instant)
    {
        if (instant)
        {
            targetOn = currentOn = on;
            level = on ? 1f : 0f;
            ApplyLevel(level);
            return;
        }
        if (on == targetOn) return;
        targetOn = on;
        switchTime = Time.time + Random.Range(0f, 2.5f); // se prenden uno por uno
    }

    void Update()
    {
        if (Time.time >= switchTime) currentOn = targetOn;
        level = Mathf.MoveTowards(level, currentOn ? 1f : 0f, fadeSpeed * Time.deltaTime);

        float shown = level;
        if (flicker && level > 0f)
        {
            // Parpadeo irregular: a veces baja casi a nada.
            float n = Mathf.PerlinNoise(flickerSeed, Time.time * 7f);
            if (n < 0.3f) shown *= 0.15f;
            else shown *= 0.85f + 0.15f * n;
        }
        ApplyLevel(shown);
    }

    void ApplyLevel(float value)
    {
        if (lampLight != null)
        {
            lampLight.enabled = value > 0.01f;
            lampLight.intensity = intensity * value;
        }
        if (bulb != null)
        {
            if (block == null) block = new MaterialPropertyBlock();
            bulb.GetPropertyBlock(block);
            block.SetColor("_EmissionColor", lightColor * (bulbGlow * value));
            bulb.SetPropertyBlock(block);
        }
    }
}
