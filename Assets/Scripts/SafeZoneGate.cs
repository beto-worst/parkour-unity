using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

/// <summary>
/// Bloqueador: la reja de la zona segura no deja pasar al jugador, al doctor ni a los zombies
/// hasta que se encienden todos los generadores (PowerSwitch). Entonces la reja baja
/// y se desactiva (equivalente a Set Visibility / Destroy Actor en Blueprints).
/// </summary>
public class SafeZoneGate : MonoBehaviour
{
    public static SafeZoneGate Instance { get; private set; }

    public Transform gate;               // la reja que se mueve
    public float openDepth = 3.4f;       // cuánto baja
    public float openTime = 2.5f;
    public Light[] indicators;           // luces rojas/verdes del marco
    public Text taskText;

    public bool IsOpen { get; private set; }

    int required;
    int activated;

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        required = FindObjectsByType<PowerSwitch>(FindObjectsSortMode.None).Length;
        SetIndicators(new Color(1f, 0.15f, 0.1f));
        UpdateText();
    }

    public void OnSwitchActivated()
    {
        activated++;
        UpdateText();
        if (activated >= required && !IsOpen) StartCoroutine(Open());
    }

    void UpdateText()
    {
        if (taskText == null) return;
        taskText.text = IsOpen ? "" : $"Generadores encendidos: {activated}/{required}  (abren la zona segura)";
    }

    IEnumerator Open()
    {
        IsOpen = true;
        SetIndicators(new Color(0.2f, 1f, 0.3f));
        if (taskText != null) taskText.text = "¡Zona segura abierta!";
        if (gate == null) yield break;

        VFX.LandingDust(gate.position, 1f);
        Vector3 start = gate.position;
        Vector3 end = start + Vector3.down * openDepth;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / openTime;
            gate.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        // Ya no bloquea: se apaga el collider y el obstáculo de navegación.
        foreach (Collider c in gate.GetComponentsInChildren<Collider>()) c.enabled = false;
        NavMeshObstacle obstacle = gate.GetComponent<NavMeshObstacle>();
        if (obstacle != null) obstacle.enabled = false;
        gate.gameObject.SetActive(false);

        yield return new WaitForSeconds(3f);
        if (taskText != null) taskText.text = "";
    }

    void SetIndicators(Color c)
    {
        if (indicators == null) return;
        foreach (Light l in indicators)
            if (l != null) l.color = c;
    }
}
