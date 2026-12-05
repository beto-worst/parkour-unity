using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Clima dinámico: Despejado, Nublado, Lluvia y Tormenta.
/// - Cambia solo cada cierto tiempo y también por eventos del nivel (al rescatar al doctor llega una tormenta).
/// - Las transiciones son graduales (como un Timeline): lluvia, nubes, viento y niebla suben o bajan poco a poco.
/// - Afecta al sol y la luz ambiental (DayNightCycle), al viento (WindController) y moja el piso (más brillante y oscuro).
/// - La tormenta tiene relámpagos con trueno. La lluvia salpica al chocar con el piso.
/// Tecla Y = siguiente clima (para probar o grabar el video).
/// </summary>
public class WeatherSystem : MonoBehaviour
{
    public enum Weather { Despejado, Nublado, Lluvia, Tormenta }

    [System.Serializable]
    public struct Preset
    {
        [Range(0f, 1f)] public float rain;
        [Range(0f, 1f)] public float clouds;
        public float extraWind;
        public float fogMultiplier;
        public bool lightning;
    }

    public Preset clear = new Preset { rain = 0f, clouds = 0f, extraWind = 0f, fogMultiplier = 1f };
    public Preset cloudy = new Preset { rain = 0f, clouds = 0.6f, extraWind = 0.3f, fogMultiplier = 1.6f };
    public Preset rainy = new Preset { rain = 0.6f, clouds = 0.85f, extraWind = 0.5f, fogMultiplier = 2.2f };
    public Preset storm = new Preset { rain = 1f, clouds = 1f, extraWind = 1.1f, fogMultiplier = 3f, lightning = true };

    [Header("Tiempo")]
    public Weather startWeather = Weather.Despejado;
    public float transitionTime = 8f;
    public bool autoChange = true;
    public Vector2 autoChangeInterval = new Vector2(70f, 110f);

    [Header("Referencias")]
    public ParticleSystem rain;
    public float maxRainRate = 1800f;
    public Light lightningLight;
    [Tooltip("Materiales del piso y muros que se ven mojados con la lluvia.")]
    public Material[] wetMaterials;
    public float wetSmoothness = 0.8f;
    public float wetDarken = 0.7f;

    public static WeatherSystem Instance { get; private set; }
    public Weather Current { get; private set; }
    public string Label => Current.ToString();

    float rainAmount, clouds, wind, fogMul = 1f, wetness;
    float nextAutoChange, lockedUntil, nextLightning;
    Transform cam;
    AudioSource rainAudio, thunderAudio;
    AudioClip thunderClip;

    readonly List<Material> wetCopies = new List<Material>();
    readonly List<float> baseSmooth = new List<float>();
    readonly List<Color> baseColor = new List<Color>();

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        WindController.ExtraStrength = 0f;
    }

    void Start()
    {
        if (Camera.main != null) cam = Camera.main.transform;
        Current = startWeather;
        Preset p = Get(Current);
        rainAmount = p.rain; clouds = p.clouds; wind = p.extraWind; fogMul = p.fogMultiplier;
        nextAutoChange = Time.time + Random.Range(autoChangeInterval.x, autoChangeInterval.y);

        SetupWetMaterials();

        // Sonidos generados por código (sin archivos de audio).
        rainAudio = gameObject.AddComponent<AudioSource>();
        rainAudio.clip = MakeRainClip();
        rainAudio.loop = true;
        rainAudio.volume = 0f;
        rainAudio.spatialBlend = 0f;
        rainAudio.Play();
        thunderAudio = gameObject.AddComponent<AudioSource>();
        thunderAudio.spatialBlend = 0f;
        thunderClip = MakeThunderClip();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.yKey.wasPressedThisFrame)
            SetWeather((Weather)(((int)Current + 1) % 4), 20f);

        if (autoChange && Time.time > nextAutoChange && Time.time > lockedUntil)
        {
            Weather next;
            do next = (Weather)Random.Range(0, 4); while (next == Current);
            SetWeather(next, 0f);
        }

        // Transición gradual hacia el clima actual.
        Preset target = Get(Current);
        float k = Time.deltaTime / Mathf.Max(0.1f, transitionTime);
        rainAmount = Mathf.MoveTowards(rainAmount, target.rain, k);
        clouds = Mathf.MoveTowards(clouds, target.clouds, k);
        wind = Mathf.MoveTowards(wind, target.extraWind, k * 2f);
        fogMul = Mathf.MoveTowards(fogMul, target.fogMultiplier, k * 3f);

        // El piso se moja con la lluvia y se seca despacio.
        if (rainAmount > 0.1f) wetness += Time.deltaTime / 12f * rainAmount;
        else wetness -= Time.deltaTime / 40f;
        wetness = Mathf.Clamp01(wetness);

        // ---- Aplicar ----
        DayNightCycle.Cloudiness = clouds;
        DayNightCycle.SunMultiplier = 1f - clouds * 0.75f;
        DayNightCycle.AmbientMultiplier = 1f - clouds * 0.4f;
        DayNightCycle.FogMultiplier = fogMul;
        WindController.ExtraStrength = wind;

        if (rain != null)
        {
            var emission = rain.emission;
            emission.rateOverTime = maxRainRate * rainAmount;
            if (cam != null) rain.transform.position = cam.position + Vector3.up * 14f + cam.forward * 5f;
        }
        if (rainAudio != null) rainAudio.volume = rainAmount * 0.45f;

        for (int i = 0; i < wetCopies.Count; i++)
        {
            wetCopies[i].SetFloat("_Smoothness", Mathf.Lerp(baseSmooth[i], wetSmoothness, wetness));
            wetCopies[i].SetColor("_BaseColor", baseColor[i] * Mathf.Lerp(1f, wetDarken, wetness));
        }

        // Relámpagos.
        if (target.lightning && clouds > 0.8f && Time.time > nextLightning)
        {
            nextLightning = Time.time + Random.Range(5f, 13f);
            StartCoroutine(Lightning());
        }
    }

    /// <summary>Cambia el clima. lockSeconds evita que el cambio automático lo quite pronto.</summary>
    public void SetWeather(Weather w, float lockSeconds)
    {
        Current = w;
        lockedUntil = Time.time + lockSeconds;
        nextAutoChange = Time.time + lockSeconds + Random.Range(autoChangeInterval.x, autoChangeInterval.y);
        if (w == Weather.Tormenta) nextLightning = Time.time + 3f;
    }

    /// <summary>Para eventos del nivel (por ejemplo, el doctor).</summary>
    public static void Trigger(Weather w, float lockSeconds)
    {
        if (Instance != null) Instance.SetWeather(w, lockSeconds);
    }

    Preset Get(Weather w)
    {
        switch (w)
        {
            case Weather.Nublado: return cloudy;
            case Weather.Lluvia: return rainy;
            case Weather.Tormenta: return storm;
            default: return clear;
        }
    }

    IEnumerator Lightning()
    {
        if (lightningLight == null) yield break;
        lightningLight.transform.rotation = Quaternion.Euler(Random.Range(40f, 70f), Random.Range(0f, 360f), 0f);
        float[] pattern = { 3.5f, 0.4f, 2.6f, 0.2f, 1.2f, 0f };
        lightningLight.enabled = true;
        foreach (float v in pattern)
        {
            lightningLight.intensity = v;
            DayNightCycle.LightningFlash = v / 3.5f;
            yield return new WaitForSeconds(Random.Range(0.04f, 0.09f));
        }
        lightningLight.enabled = false;
        DayNightCycle.LightningFlash = 0f;

        // El trueno llega después del relámpago.
        yield return new WaitForSeconds(Random.Range(0.4f, 2f));
        if (thunderAudio != null) thunderAudio.PlayOneShot(thunderClip, Random.Range(0.6f, 1f));
    }

    /// <summary>Copia los materiales del piso para poder mojarlos sin modificar los originales.</summary>
    void SetupWetMaterials()
    {
        if (wetMaterials == null) return;
        var map = new Dictionary<Material, Material>();
        foreach (Material m in wetMaterials)
        {
            if (m == null || map.ContainsKey(m)) continue;
            Material copy = new Material(m);
            map[m] = copy;
            wetCopies.Add(copy);
            baseSmooth.Add(m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.2f);
            baseColor.Add(m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white);
        }
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && map.TryGetValue(mats[i], out Material copy)) { mats[i] = copy; changed = true; }
            if (changed) r.sharedMaterials = mats;
        }
    }

    // ---------- Sonido procedural ----------

    static AudioClip MakeRainClip()
    {
        const int rate = 44100;
        int n = rate * 3;
        float[] data = new float[n];
        float low = 0f;
        System.Random r = new System.Random(3);
        for (int i = 0; i < n; i++)
        {
            float white = (float)r.NextDouble() * 2f - 1f;
            low += 0.25f * (white - low);                         // ruido suave (lluvia de fondo)
            float drop = r.NextDouble() < 0.0015 ? ((float)r.NextDouble() - 0.5f) * 0.8f : 0f; // gotas
            data[i] = low * 0.6f + drop;
        }
        // Funde el inicio y el final para que el loop no haga "clic".
        int fade = rate / 10;
        for (int i = 0; i < fade; i++)
        {
            float t = (float)i / fade;
            data[i] = data[i] * t + data[n - fade + i] * (1f - t);
        }
        AudioClip clip = AudioClip.Create("Rain", n - fade, 1, rate, false);
        float[] trimmed = new float[n - fade];
        System.Array.Copy(data, trimmed, n - fade);
        clip.SetData(trimmed, 0);
        return clip;
    }

    static AudioClip MakeThunderClip()
    {
        const int rate = 44100;
        int n = (int)(rate * 3.5f);
        float[] data = new float[n];
        float brown = 0f;
        System.Random r = new System.Random(9);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float white = (float)r.NextDouble() * 2f - 1f;
            brown = (brown + 0.02f * white) / 1.02f;            // ruido grave
            float env = Mathf.Clamp01(t / 0.05f) * Mathf.Exp(-t * 1.1f) * (0.7f + 0.3f * Mathf.Sin(t * 9f));
            data[i] = Mathf.Clamp(brown * 14f * env, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create("Thunder", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
