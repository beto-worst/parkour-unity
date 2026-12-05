using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Ciclo de día y noche (iluminación dinámica):
/// - Mueve el sol (y la luna de noche) y cambia su color e intensidad.
/// - Cambia el cielo (skybox procedural), la luz ambiental y la niebla.
/// - De noche prende los faroles y las ventanas de los edificios.
/// Mantén presionada la tecla T para adelantar el tiempo.
/// </summary>
public class DayNightCycle : MonoBehaviour
{
    [Header("Tiempo")]
    [Tooltip("Segundos reales que dura un día completo.")]
    public float dayLengthSeconds = 300f;
    [Range(0f, 1f)]
    [Tooltip("Hora inicial: 0 = medianoche, 0.25 = 6:00, 0.5 = mediodía, 0.75 = 18:00.")]
    public float startTime = 0.69f;
    public float fastForwardMultiplier = 25f;
    public float sunYaw = -30f;

    [Header("Referencias")]
    public Light sun;
    public Text clockText;
    [Tooltip("Materiales que brillan de noche (ventanas). Se copian al iniciar para no modificar los originales.")]
    public Material[] nightEmissiveMaterials;
    public float windowEmission = 1.6f;

    [Header("Colores")]
    public Color noonSunColor = new Color(1f, 0.96f, 0.88f);
    public Color horizonSunColor = new Color(1f, 0.52f, 0.28f);
    public Color moonColor = new Color(0.55f, 0.65f, 0.95f);
    public float sunIntensity = 1.3f;
    public float moonIntensity = 0.3f;

    public Color daySky = new Color(0.55f, 0.65f, 0.8f);
    public Color dayEquator = new Color(0.45f, 0.47f, 0.5f);
    public Color dayGround = new Color(0.25f, 0.23f, 0.2f);
    public Color sunsetSky = new Color(0.65f, 0.45f, 0.4f);
    public Color nightSky = new Color(0.06f, 0.08f, 0.15f);
    public Color nightEquator = new Color(0.04f, 0.05f, 0.09f);
    public Color nightGround = new Color(0.02f, 0.02f, 0.03f);

    public Color dayFog = new Color(0.62f, 0.68f, 0.75f);
    public Color sunsetFog = new Color(0.72f, 0.55f, 0.45f);
    public Color nightFog = new Color(0.04f, 0.05f, 0.09f);
    public float dayFogDensity = 0.010f;
    public float nightFogDensity = 0.022f;

    /// <summary>Hora actual (0..1).</summary>
    public float TimeOfDay { get; private set; }
    /// <summary>0 = de día, 1 = de noche.</summary>
    public static float NightFactor { get; private set; }

    // Los ajusta el clima (WeatherSystem) y la niebla reactiva (ReactiveFog).
    public static float SunMultiplier = 1f, AmbientMultiplier = 1f, FogMultiplier = 1f, FogBoost = 1f;
    public static float Cloudiness = 0f, LightningFlash = 0f;

    readonly List<Material> runtimeEmissive = new List<Material>();
    readonly List<Color> baseEmission = new List<Color>();
    Material skyInstance;
    bool lampsOn;

    void Start()
    {
        TimeOfDay = startTime;
        SunMultiplier = AmbientMultiplier = FogMultiplier = FogBoost = 1f;
        Cloudiness = LightningFlash = 0f;
        if (sun == null) sun = RenderSettings.sun;

        // Copia del cielo para no modificar el material original del proyecto.
        if (RenderSettings.skybox != null)
        {
            skyInstance = new Material(RenderSettings.skybox);
            RenderSettings.skybox = skyInstance;
        }

        SetupEmissiveCopies();
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;

        Apply();
        lampsOn = NightFactor > 0.45f;
        StreetLamp.SetAll(lampsOn, instant: true);
    }

    void Update()
    {
        float speed = 1f;
        if (Keyboard.current != null && Keyboard.current.tKey.isPressed)
            speed = fastForwardMultiplier;

        TimeOfDay = Mathf.Repeat(TimeOfDay + Time.deltaTime * speed / dayLengthSeconds, 1f);
        Apply();

        // Prende / apaga los faroles (con un poco de histéresis).
        if (!lampsOn && NightFactor > 0.5f) { lampsOn = true; StreetLamp.SetAll(true, false); }
        else if (lampsOn && NightFactor < 0.35f) { lampsOn = false; StreetLamp.SetAll(false, false); }
    }

    void Apply()
    {
        float angle = TimeOfDay * 360f - 90f;                                // -90 a medianoche, 90 a mediodía
        float elevation = Mathf.Sin((TimeOfDay * 2f - 0.5f) * Mathf.PI);     // -1..1
        float day = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.2f, elevation));
        float sunset = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(elevation) / 0.35f);
        NightFactor = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.05f, elevation));

        // ---- Sol / luna ----
        if (sun != null)
        {
            if (elevation >= 0f)
            {
                sun.transform.rotation = Quaternion.Euler(angle, sunYaw, 0f);
                sun.intensity = sunIntensity * Mathf.SmoothStep(0f, 1f, elevation / 0.25f);
                sun.color = Color.Lerp(horizonSunColor, noonSunColor, Mathf.SmoothStep(0f, 1f, elevation / 0.45f));
            }
            else
            {
                // De noche la misma luz hace de luna (del lado opuesto, azulada y tenue).
                sun.transform.rotation = Quaternion.Euler(angle + 180f, sunYaw, 0f);
                sun.intensity = moonIntensity * Mathf.SmoothStep(0f, 1f, -elevation / 0.2f);
                sun.color = moonColor;
            }
            sun.intensity *= SunMultiplier;
            sun.enabled = sun.intensity > 0.001f;
        }

        // ---- Luz ambiental ----
        Color sky = Color.Lerp(nightSky, daySky, day);
        sky = Color.Lerp(sky, sunsetSky, sunset * day * 0.7f);
        Color flash = new Color(0.55f, 0.6f, 0.8f) * LightningFlash;
        RenderSettings.ambientSkyColor = sky * AmbientMultiplier + flash;
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEquator, dayEquator, day) * AmbientMultiplier + flash * 0.7f;
        RenderSettings.ambientGroundColor = Color.Lerp(nightGround, dayGround, day) * AmbientMultiplier;

        // ---- Niebla ----
        Color fog = Color.Lerp(nightFog, dayFog, day);
        fog = Color.Lerp(fog, sunsetFog, sunset * day * 0.8f);
        float gray = fog.grayscale * 0.85f;
        RenderSettings.fogColor = Color.Lerp(fog, new Color(gray, gray, gray * 1.05f), Cloudiness * 0.8f) + flash * 0.3f;
        RenderSettings.fogDensity = Mathf.Lerp(nightFogDensity, dayFogDensity, day) * FogMultiplier * FogBoost;

        // ---- Cielo ----
        if (skyInstance != null)
        {
            if (skyInstance.HasProperty("_Exposure")) skyInstance.SetFloat("_Exposure", Mathf.Lerp(0.12f, 1.3f, day) * Mathf.Lerp(1f, 0.45f, Cloudiness) + LightningFlash);
            if (skyInstance.HasProperty("_AtmosphereThickness"))
                skyInstance.SetFloat("_AtmosphereThickness", Mathf.Lerp(0.7f, 1f, day) + sunset * 0.5f);
        }

        // ---- Ventanas iluminadas ----
        for (int i = 0; i < runtimeEmissive.Count; i++)
            runtimeEmissive[i].SetColor("_EmissionColor", baseEmission[i] * (windowEmission * NightFactor));

        // ---- Reloj ----
        if (clockText != null)
        {
            int minutes = Mathf.FloorToInt(TimeOfDay * 24f * 60f);
            string weather = WeatherSystem.Instance != null ? "  ·  " + WeatherSystem.Instance.Label : "";
            clockText.text = $"Hora {minutes / 60:00}:{minutes % 60:00}{weather}   (T: adelantar hora · Y: cambiar clima)";
        }
    }

    /// <summary>Hace copias de los materiales de ventanas y las pone en todos los objetos que los usan.</summary>
    void SetupEmissiveCopies()
    {
        if (nightEmissiveMaterials == null || nightEmissiveMaterials.Length == 0) return;

        var map = new Dictionary<Material, Material>();
        foreach (Material original in nightEmissiveMaterials)
        {
            if (original == null || map.ContainsKey(original)) continue;
            Material copy = new Material(original);
            copy.EnableKeyword("_EMISSION");
            map[original] = copy;
            runtimeEmissive.Add(copy);
            baseEmission.Add(Color.white);
        }

        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] != null && map.TryGetValue(mats[i], out Material copy))
                {
                    mats[i] = copy;
                    changed = true;
                }
            }
            if (changed) r.sharedMaterials = mats;
        }
    }
}
