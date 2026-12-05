using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// NPC que da munición. Entra a su Trigger (círculo alrededor) y presiona E.
/// Tiene un pequeño tiempo de espera entre cada entrega.
/// </summary>
public class AmmoNPC : MonoBehaviour, IPlayerTriggerListener
{
    public int ammoPerVisit = 36;
    public float cooldown = 3f;
    public float turnSpeed = 5f;

    [Header("Referencias")]
    public Text promptText;        // texto en el HUD (abajo al centro)
    public Transform marker;       // rombo amarillo que flota encima del NPC

    [Header("Audio (opcional)")]
    public AudioClip giveSound;

    PlayerGun gun;
    float readyTime;
    float messageUntil;
    string message;
    Vector3 markerBase;
    bool showingPrompt;
    bool playerInside;   // lo cambia el InteractTrigger

    public void OnPlayerEnter()
    {
        playerInside = true;
        // Diálogo breve al llegar.
        message = "Soldado: ¡Hey! Si necesitas balas, presiona E";
        messageUntil = Time.time + 2f;
    }

    public void OnPlayerExit() => playerInside = false;

    void Start()
    {
        gun = FindAnyObjectByType<PlayerGun>();
        if (marker != null) markerBase = marker.localPosition;
        if (promptText != null) promptText.enabled = false;
    }

    void Update()
    {
        AnimateMarker();

        bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        if (gun == null || !playing)
        {
            SetPrompt(null);
            return;
        }

        Vector3 toPlayer = gun.transform.position - transform.position;
        toPlayer.y = 0f;
        bool near = playerInside;

        if (near)
        {
            // El NPC voltea a ver al jugador.
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(toPlayer.normalized), turnSpeed * Time.deltaTime);

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && Time.time >= readyTime)
                GiveAmmo();
        }

        // Qué texto mostrar.
        if (Time.time < messageUntil)
            SetPrompt(message);
        else if (near && Time.time < readyTime)
            SetPrompt($"Espera {Mathf.CeilToInt(readyTime - Time.time)} s...");
        else if (near)
            SetPrompt("Presiona E para pedir munición");
        else
            SetPrompt(null);
    }

    void GiveAmmo()
    {
        int added = gun.AddAmmo(ammoPerVisit);
        if (added > 0)
        {
            message = $"+{added} balas";
            readyTime = Time.time + cooldown;
            VFX.AmmoBurst(gun.transform.position + Vector3.up * 1.2f);
            if (giveSound != null) AudioSource.PlayClipAtPoint(giveSound, transform.position, 0.8f);
        }
        else
        {
            message = "Ya tienes la munición al máximo";
        }
        messageUntil = Time.time + 1.5f;
    }

    void SetPrompt(string text)
    {
        if (promptText == null) return;
        bool show = !string.IsNullOrEmpty(text);
        if (show) promptText.text = text;
        if (show != showingPrompt)
        {
            promptText.enabled = show;
            showingPrompt = show;
        }
    }

    void AnimateMarker()
    {
        if (marker == null) return;
        marker.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
        marker.localPosition = markerBase + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.12f);
    }
}
