using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Medidor de rendimiento (equivale a "Stat FPS" de Unreal). Tecla F3 para mostrar u ocultar.
/// Muestra FPS, milisegundos por cuadro, partículas vivas, escombros y clima actual.
/// </summary>
public class FPSCounter : MonoBehaviour
{
    public Text text;
    public bool visible = false;
    public float refreshInterval = 0.5f;

    float timer;
    int frames;
    float accumulated;

    void Start()
    {
        if (text != null) text.enabled = visible;
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f3Key.wasPressedThisFrame)
        {
            visible = !visible;
            if (text != null) text.enabled = visible;
        }

        frames++;
        accumulated += Time.unscaledDeltaTime;
        timer += Time.unscaledDeltaTime;
        if (timer < refreshInterval || text == null || !visible) return;

        float fps = frames / accumulated;
        float ms = accumulated / frames * 1000f;
        frames = 0;
        accumulated = 0f;
        timer = 0f;

        int particles = 0;
        foreach (ParticleSystem ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            particles += ps.particleCount;

        string weather = WeatherSystem.Instance != null ? WeatherSystem.Instance.Label : "-";
        text.text = $"FPS: {fps:0}  ({ms:0.0} ms)\nPartículas: {particles}\nEscombros: {Debris.Alive}\nClima: {weather}";
        text.color = fps >= 50f ? new Color(0.5f, 1f, 0.5f) : fps >= 30f ? new Color(1f, 0.9f, 0.4f) : new Color(1f, 0.4f, 0.4f);
    }
}
