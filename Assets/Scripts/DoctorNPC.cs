using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Misión de escolta: el doctor espera en la esquina superior izquierda.
/// Cuando el jugador se acerca, empieza a seguirlo. Si llega a la zona
/// verde (esquina inferior derecha), la misión se completa.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class DoctorNPC : MonoBehaviour, IPlayerTriggerListener
{
    public enum DoctorState { Waiting, Following, Arrived }

    [Header("Seguir al jugador")]
    public float followDistance = 2.5f;  // se detiene a esta distancia del jugador
    public float walkSpeed = 5f;
    public float catchUpSpeed = 7.5f;    // corre si se queda lejos
    public float catchUpDistance = 7f;
    public float turnSpeed = 8f;
    [Tooltip("Si se queda atorado y más lejos que esto, aparece detrás del jugador.")]
    public float teleportDistance = 22f;

    [Header("Destino")]
    public Transform goal;               // centro de la zona verde
    public float goalRadius = 2.5f;
    public int scoreReward = 200;

    [Header("Referencias")]
    public Text objectiveText;           // texto de objetivo arriba al centro
    public Transform marker;             // cruz roja flotando encima del doctor

    public DoctorState State { get; private set; } = DoctorState.Waiting;

    CharacterController controller;
    Transform player;
    PlayerHealth playerHealth;
    Vector3 markerBase;
    float messageUntil;
    string message;
    float stuckTimer;
    Vector3 lastPosition;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Start()
    {
        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null)
        {
            player = pc.transform;
            playerHealth = pc.GetComponent<PlayerHealth>();
        }
        if (marker != null) markerBase = marker.localPosition;
        lastPosition = transform.position;
    }

    void Update()
    {
        AnimateMarker();
        UpdateObjectiveText();

        bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
        if (!playing || player == null) return;

        switch (State)
        {
            case DoctorState.Waiting: UpdateWaiting(); break;
            case DoctorState.Following: UpdateFollowing(); break;
            case DoctorState.Arrived: if (controller.enabled) controller.SimpleMove(Vector3.zero); break;
        }
    }

    // ---------- Estados ----------

    void UpdateWaiting()
    {
        controller.SimpleMove(Vector3.zero); // solo gravedad
    }

    /// <summary>El jugador entró al Trigger del doctor: empieza a seguirlo.</summary>
    public void OnPlayerEnter()
    {
        if (State != DoctorState.Waiting || PlayerIsDead()) return;
        State = DoctorState.Following;
        ShowMessage("Doctor: ¡Gracias por sacarme! Viene una tormenta, llévame a la zona segura", 3.5f);
        WeatherSystem.Trigger(WeatherSystem.Weather.Tormenta, 90f); // evento: llega la tormenta
    }

    public void OnPlayerExit() { }

    void UpdateFollowing()
    {
        if (PlayerIsDead())
        {
            controller.SimpleMove(Vector3.zero);
            return;
        }

        // ¿Ya llegó a la zona?
        if (goal != null && FlatDistance(goal.position) <= goalRadius)
        {
            CompleteMission();
            return;
        }

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        float dist = toPlayer.magnitude;

        if (dist > followDistance)
        {
            float speed = dist > catchUpDistance ? catchUpSpeed : walkSpeed;
            Vector3 dir = toPlayer.normalized;
            controller.SimpleMove(dir * speed);
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }
        else
        {
            controller.SimpleMove(Vector3.zero);
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(toPlayer.normalized), turnSpeed * Time.deltaTime);
        }

        CheckStuck(dist);
    }

    /// <summary>
    /// Si el doctor está lejos y casi no se mueve por 2 segundos (atorado en una caja
    /// o el jugador subió a una plataforma), aparece detrás del jugador.
    /// </summary>
    void CheckStuck(float dist)
    {
        float moved = (transform.position - lastPosition).magnitude;
        lastPosition = transform.position;

        bool shouldMove = dist > followDistance + 1f;
        if (shouldMove && moved < 0.5f * Time.deltaTime)
            stuckTimer += Time.deltaTime;
        else
            stuckTimer = 0f;

        if (dist > teleportDistance || (stuckTimer > 2f && dist > catchUpDistance))
        {
            TeleportBehindPlayer();
            stuckTimer = 0f;
        }
    }

    void TeleportBehindPlayer()
    {
        Vector3 behind = player.position - player.forward * followDistance;

        // Busca el suelo debajo de ese punto.
        if (Physics.Raycast(behind + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 15f, ~0,
                QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform))
            behind = hit.point;

        controller.enabled = false;
        transform.position = behind + Vector3.up * 0.1f;
        controller.enabled = true;
        lastPosition = transform.position;
        VFX.AmmoBurst(transform.position + Vector3.up);
    }

    void CompleteMission()
    {
        State = DoctorState.Arrived;
        if (GameManager.Instance != null)
            GameManager.Instance.AddScore(scoreReward);
        VFX.MissionComplete(transform.position + Vector3.up * 1.5f);
        ShowMessage($"¡Misión cumplida! El doctor está a salvo (+{scoreReward})", 5f);
        WeatherSystem.Trigger(WeatherSystem.Weather.Despejado, 60f); // evento: se despeja
        if (marker != null) marker.gameObject.SetActive(false);
        StartCoroutine(DisappearRoutine());
    }

    [Header("Al entregar")]
    public float disappearTime = 0.6f;     // segundos que tarda en encogerse
    public bool hideGoalOnComplete = false; // ponlo en true si también quieres ocultar la zona verde

    /// <summary>El doctor se encoge y desaparece (el script sigue vivo para el texto de objetivo).</summary>
    System.Collections.IEnumerator DisappearRoutine()
    {
        Vector3 startScale = transform.localScale;
        float t = 0f;
        while (t < disappearTime)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t / disappearTime);
            yield return null;
        }

        VFX.MissionComplete(transform.position + Vector3.up);

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
        foreach (Collider c in GetComponentsInChildren<Collider>())
            c.enabled = false; // incluye el CharacterController y el trigger

        if (hideGoalOnComplete && goal != null)
            goal.gameObject.SetActive(false);
    }

    // ---------- UI ----------

    void UpdateObjectiveText()
    {
        if (objectiveText == null) return;

        if (Time.time < messageUntil)
        {
            objectiveText.text = message;
            return;
        }

        switch (State)
        {
            case DoctorState.Waiting:
                objectiveText.text = "Objetivo: rescata al doctor de la clínica (dispárale a la puerta)";
                break;
            case DoctorState.Following:
                int meters = goal != null ? Mathf.CeilToInt(FlatDistance(goal.position)) : 0;
                objectiveText.text = $"Objetivo: lleva al doctor a la zona verde ({meters} m)";
                break;
            case DoctorState.Arrived:
                objectiveText.text = "¡Misión cumplida!";
                break;
        }
    }

    void ShowMessage(string text, float seconds)
    {
        message = text;
        messageUntil = Time.time + seconds;
    }

    // ---------- Utilidades ----------

    void AnimateMarker()
    {
        if (marker == null) return;
        marker.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);
        marker.localPosition = markerBase + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.12f);
    }

    float FlatDistance(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    bool PlayerIsDead() => playerHealth != null && playerHealth.IsDead;
}
