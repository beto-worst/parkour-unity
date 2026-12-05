using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Generador con palanca. Entra a su Trigger y presiona E para encenderlo.
/// Cuando todos los generadores están encendidos, se abre la reja de la zona segura (SafeZoneGate).
/// </summary>
public class PowerSwitch : MonoBehaviour, IPlayerTriggerListener
{
    public Transform lever;
    public Light statusLight;
    public Renderer statusBulb;
    public Text promptText;
    public Color offColor = new Color(1f, 0.15f, 0.1f);
    public Color onColor = new Color(0.2f, 1f, 0.3f);

    public bool IsOn { get; private set; }

    bool playerInside;
    bool showingPrompt;
    MaterialPropertyBlock block;

    void Start()
    {
        block = new MaterialPropertyBlock();
        SetStatusColor(offColor);
        if (lever != null) lever.localRotation = Quaternion.Euler(-40f, 0f, 0f);
    }

    public void OnPlayerEnter() => playerInside = true;
    public void OnPlayerExit() => playerInside = false;

    void Update()
    {
        bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        bool canUse = playing && playerInside && !IsOn;

        if (canUse && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            Activate();

        SetPrompt(playing && playerInside && !IsOn);
    }

    void Activate()
    {
        IsOn = true;
        SetStatusColor(onColor);
        VFX.MetalSparks(transform.position + Vector3.up * 1.4f);
        StartCoroutine(PullLever());
        if (SafeZoneGate.Instance != null) SafeZoneGate.Instance.OnSwitchActivated();
    }

    IEnumerator PullLever()
    {
        if (lever == null) yield break;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 3f;
            lever.localRotation = Quaternion.Euler(Mathf.Lerp(-40f, 40f, t), 0f, 0f);
            yield return null;
        }
    }

    void SetStatusColor(Color c)
    {
        if (statusLight != null) statusLight.color = c;
        if (statusBulb != null)
        {
            statusBulb.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_EmissionColor", c * 3f);
            statusBulb.SetPropertyBlock(block);
        }
    }

    void SetPrompt(bool show)
    {
        if (promptText == null || show == showingPrompt) return;
        showingPrompt = show;
        promptText.text = "Presiona E para encender el generador";
        promptText.enabled = show;
    }
}
