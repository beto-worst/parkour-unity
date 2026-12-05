using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Efecto de contorno de pantalla (viñeta). Se pone ROJO cuando un zombie te muerde
/// y VERDE cuando agarras una curación. Va en el Canvas.
/// La textura de la viñeta se genera por código (no necesitas imágenes).
/// </summary>
public class ScreenFX : MonoBehaviour
{
    public static ScreenFX Instance { get; private set; }

    public Image vignette;               // imagen que cubre toda la pantalla
    public float fadeSpeed = 1.6f;       // qué tan rápido se desvanece
    [Tooltip("Con poca vida el borde se queda rojo suavemente.")]
    public float lowHealthThreshold = 0.3f;

    public Color hurtColor = new Color(0.9f, 0.05f, 0.05f);
    public Color healColor = new Color(0.15f, 1f, 0.3f);

    PlayerHealth playerHealth;
    Color currentColor;
    float intensity;

    void Awake()
    {
        Instance = this;
        if (vignette != null)
        {
            vignette.sprite = CreateVignetteSprite(256);
            vignette.raycastTarget = false;
            vignette.color = Color.clear;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        playerHealth = FindAnyObjectByType<PlayerHealth>();
    }

    void Update()
    {
        if (vignette == null) return;

        // Usa tiempo sin escala para que el efecto se desvanezca aunque el juego esté en pausa.
        intensity = Mathf.MoveTowards(intensity, 0f, fadeSpeed * Time.unscaledDeltaTime);

        // Borde rojo constante y suave si te queda poca vida.
        float lowHealth = 0f;
        if (playerHealth != null && !playerHealth.IsDead && playerHealth.maxHealth > 0f)
        {
            float pct = playerHealth.CurrentHealth / playerHealth.maxHealth;
            if (pct < lowHealthThreshold)
                lowHealth = (1f - pct / lowHealthThreshold) * (0.35f + 0.1f * Mathf.Sin(Time.time * 6f));
        }

        if (intensity >= lowHealth)
            vignette.color = new Color(currentColor.r, currentColor.g, currentColor.b, intensity);
        else
            vignette.color = new Color(hurtColor.r, hurtColor.g, hurtColor.b, lowHealth);
    }

    /// <summary>Mordida de zombie: borde rojo.</summary>
    public static void Hurt() { if (Instance != null) Instance.Flash(Instance.hurtColor, 0.85f); }

    /// <summary>Curación: borde verde.</summary>
    public static void Heal() { if (Instance != null) Instance.Flash(Instance.healColor, 0.8f); }

    public void Flash(Color color, float strength)
    {
        currentColor = color;
        intensity = Mathf.Max(intensity, strength);
    }

    /// <summary>Textura transparente al centro y opaca en los bordes.</summary>
    static Sprite CreateVignetteSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f; // 0 al centro, 1 en la esquina
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
