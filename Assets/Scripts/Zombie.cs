using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// IA del zombie con máquina de estados (equivalente al Behavior Tree de Unreal):
///
///   PATRULLAJE  -> camina entre PatrolPoints (equivalente a Target Points) usando el NavMesh.
///   DETECCIÓN   -> te vio (cono de visión + línea de vista) o te oyó: se detiene y grita.
///   PERSECUCIÓN -> te sigue por el NavMesh esquivando obstáculos.
///   ATAQUE      -> si estás cerca, te pega cada cierto tiempo.
///   BÚSQUEDA    -> si te pierde de vista, va a tu última posición conocida y luego vuelve a patrullar.
///
/// El color de la esfera encima de su cabeza muestra el estado actual.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class Zombie : MonoBehaviour
{
    public enum ZombieState { Patrol, Detect, Chase, Attack, Search }

    [Header("Patrullaje")]
    public float patrolSpeed = 1.6f;
    public float patrolRadius = 15f;        // elige puntos de patrulla dentro de este radio
    public float minPatrolWait = 1f;
    public float maxPatrolWait = 3f;

    [Header("Vista (como Pawn Sensing / AI Perception)")]
    public float sightRange = 16f;          // qué tan lejos ve
    [Range(10f, 360f)] public float viewAngle = 120f; // ancho del cono de visión
    public float hearingRange = 4f;         // te detecta aunque estés a su espalda
    public float eyeHeight = 1.9f;
    public float loseSightTime = 3f;        // segundos sin verte antes de ir a buscarte
    public float detectPause = 0.6f;        // se queda quieto al verte (reacción)

    [Header("Persecución y ataque")]
    public float chaseSpeed = 3.4f;
    public float attackRange = 1.6f;
    public float damage = 15f;
    public float attackCooldown = 1f;
    public float turnSpeed = 8f;

    [Header("Indicador de estado (esfera sobre la cabeza)")]
    public Renderer stateIcon;
    public Color patrolColor = new Color(0.3f, 0.9f, 0.3f);
    public Color detectColor = new Color(1f, 0.9f, 0.1f);
    public Color chaseColor = new Color(1f, 0.5f, 0.1f);
    public Color attackColor = new Color(1f, 0.1f, 0.1f);
    public Color searchColor = new Color(0.3f, 0.6f, 1f);

    [Header("Audio")]
    public AudioClip groanSound;

    /// <summary>Estado actual (también se ve en el Inspector en modo Play).</summary>
    [SerializeField] ZombieState currentState = ZombieState.Patrol;
    public ZombieState State => currentState;

    // Lista de zombies vivos (para avisarles cuando hay un disparo).
    static readonly List<Zombie> all = new List<Zombie>();

    NavMeshAgent agent;
    AudioSource audioSource;
    Transform player;
    PlayerHealth playerHealth;
    MaterialPropertyBlock iconBlock;

    float stateTimer;
    float waitTimer;
    float lastAttackTime;
    float lastSeenTime = -999f;
    float nextRepathTime;
    Vector3 lastKnownPosition;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        audioSource = GetComponent<AudioSource>();
        iconBlock = new MaterialPropertyBlock();
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void Start()
    {
        PlayerHealth ph = FindAnyObjectByType<PlayerHealth>();
        if (ph != null)
        {
            playerHealth = ph;
            player = ph.transform;
        }

        // Asegura que el zombie quede pegado al NavMesh.
        if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            agent.Warp(hit.position);

        EnterState(ZombieState.Patrol);
    }

    void Update()
    {
        if (transform.position.y < -20f) { Destroy(gameObject); return; }
        if (!agent.isOnNavMesh) return;

        bool playerAlive = player != null && playerHealth != null && !playerHealth.IsDead;
        if (!playerAlive)
        {
            if (currentState != ZombieState.Patrol) EnterState(ZombieState.Patrol);
            UpdatePatrol(false);
            return;
        }

        bool seesPlayer = CanSeePlayer();
        if (seesPlayer)
        {
            lastSeenTime = Time.time;
            lastKnownPosition = player.position;
        }

        switch (currentState)
        {
            case ZombieState.Patrol: UpdatePatrol(seesPlayer); break;
            case ZombieState.Detect: UpdateDetect(); break;
            case ZombieState.Chase: UpdateChase(); break;
            case ZombieState.Attack: UpdateAttack(); break;
            case ZombieState.Search: UpdateSearch(seesPlayer); break;
        }
    }

    // =================== ESTADOS ===================

    void EnterState(ZombieState next)
    {
        currentState = next;
        stateTimer = 0f;
        UpdateStateIcon();

        switch (next)
        {
            case ZombieState.Patrol:
                agent.isStopped = false;
                agent.speed = patrolSpeed;
                agent.stoppingDistance = 0.3f;
                waitTimer = Random.Range(minPatrolWait, maxPatrolWait);
                GoToRandomPatrolPoint();
                break;

            case ZombieState.Detect:
                agent.isStopped = true;
                agent.ResetPath();
                PlayGroan();
                break;

            case ZombieState.Chase:
                agent.isStopped = false;
                agent.speed = chaseSpeed;
                agent.stoppingDistance = attackRange * 0.8f;
                nextRepathTime = 0f;
                break;

            case ZombieState.Attack:
                agent.isStopped = true;
                agent.ResetPath();
                break;

            case ZombieState.Search:
                agent.isStopped = false;
                agent.speed = patrolSpeed * 1.5f;
                agent.stoppingDistance = 0.5f;
                agent.SetDestination(lastKnownPosition);
                waitTimer = 2f;
                break;
        }
    }

    void UpdatePatrol(bool seesPlayer)
    {
        if (seesPlayer)
        {
            EnterState(ZombieState.Detect);
            return;
        }

        // Llegó al punto: espera un poco y elige otro.
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                waitTimer = Random.Range(minPatrolWait, maxPatrolWait);
                GoToRandomPatrolPoint();
            }
        }
    }

    void UpdateDetect()
    {
        FaceTowards(player.position);
        stateTimer += Time.deltaTime;
        if (stateTimer >= detectPause)
            EnterState(ZombieState.Chase);
    }

    void UpdateChase()
    {
        float dist = FlatDistance(player.position);

        if (dist <= attackRange)
        {
            EnterState(ZombieState.Attack);
            return;
        }

        // Lo perdió de vista demasiado tiempo: va a buscarlo.
        if (Time.time - lastSeenTime > loseSightTime)
        {
            EnterState(ZombieState.Search);
            return;
        }

        // Recalcula el camino 5 veces por segundo (más barato que cada frame).
        if (Time.time >= nextRepathTime)
        {
            nextRepathTime = Time.time + 0.2f;
            agent.SetDestination(player.position);
        }
    }

    void UpdateAttack()
    {
        FaceTowards(player.position);

        if (FlatDistance(player.position) > attackRange * 1.25f)
        {
            EnterState(ZombieState.Chase);
            return;
        }

        if (Time.time - lastAttackTime >= attackCooldown)
        {
            lastAttackTime = Time.time;
            playerHealth.TakeDamage(damage);
        }
    }

    void UpdateSearch(bool seesPlayer)
    {
        if (seesPlayer)
        {
            EnterState(ZombieState.Chase);
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            waitTimer -= Time.deltaTime;
            // Mira alrededor mientras espera.
            transform.Rotate(Vector3.up, 120f * Time.deltaTime);
            if (waitTimer <= 0f)
                EnterState(ZombieState.Patrol);
        }
    }

    // =================== SENTIDOS ===================

    /// <summary>
    /// Te ve si: estás dentro del rango, dentro del cono de visión y no hay una pared en medio.
    /// Si estás muy cerca (hearingRange) te detecta aunque estés a su espalda.
    /// </summary>
    bool CanSeePlayer()
    {
        Vector3 eyes = transform.position + Vector3.up * eyeHeight;
        Vector3 target = player.position + Vector3.up * 1.4f;
        Vector3 toTarget = target - eyes;
        float dist = toTarget.magnitude;

        if (dist > sightRange) return false;
        if (dist <= hearingRange) return true;

        Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
        if (Vector3.Angle(transform.forward, flatDir) > viewAngle * 0.5f) return false;

        // Línea de vista: ¿hay algo entre sus ojos y el jugador?
        if (Physics.Raycast(eyes, toTarget.normalized, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)) return true; // se golpeó a sí mismo, ignorar
            return hit.collider.transform.IsChildOf(player);
        }
        return true;
    }

    /// <summary>Escuchó un ruido (por ejemplo, un disparo): va a investigar.</summary>
    public void HearNoise(Vector3 position)
    {
        if (currentState == ZombieState.Patrol || currentState == ZombieState.Search)
        {
            lastKnownPosition = position;
            EnterState(ZombieState.Search);
        }
    }

    /// <summary>Lo llama ZombieHealth cuando recibe un balazo: va directo por el jugador.</summary>
    public void OnDamaged()
    {
        if (player == null) return;
        lastSeenTime = Time.time;
        lastKnownPosition = player.position;
        if (currentState == ZombieState.Patrol || currentState == ZombieState.Search)
            EnterState(ZombieState.Chase);
    }

    /// <summary>Avisa a todos los zombies dentro del radio (lo usa la pistola al disparar).</summary>
    public static void AlertNearby(Vector3 position, float radius)
    {
        for (int i = all.Count - 1; i >= 0; i--)
        {
            Zombie z = all[i];
            if (z != null && Vector3.Distance(z.transform.position, position) <= radius)
                z.HearNoise(position);
        }
    }

    // =================== UTILIDADES ===================

    void GoToRandomPatrolPoint()
    {
        PatrolPoint point = PatrolPoint.GetRandomNear(transform.position, patrolRadius);
        Vector3 destination;
        if (point != null)
        {
            destination = point.transform.position;
        }
        else
        {
            // Sin puntos de patrulla: camina a un lugar al azar cerca.
            Vector2 r = Random.insideUnitCircle * 6f;
            destination = transform.position + new Vector3(r.x, 0f, r.y);
        }

        if (NavMesh.SamplePosition(destination, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    void FaceTowards(Vector3 position)
    {
        Vector3 dir = position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation,
            Quaternion.LookRotation(dir.normalized), turnSpeed * Time.deltaTime);
    }

    float FlatDistance(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    void PlayGroan()
    {
        if (audioSource != null && groanSound != null)
            audioSource.PlayOneShot(groanSound);
    }

    void UpdateStateIcon()
    {
        if (stateIcon == null) return;
        Color c = currentState switch
        {
            ZombieState.Patrol => patrolColor,
            ZombieState.Detect => detectColor,
            ZombieState.Chase => chaseColor,
            ZombieState.Attack => attackColor,
            _ => searchColor,
        };
        iconBlock.SetColor("_BaseColor", c);
        iconBlock.SetColor("_Color", c);
        stateIcon.SetPropertyBlock(iconBlock);
    }

    // Dibuja el rango de visión en la vista Scene (selecciona un zombie para verlo).
    void OnDrawGizmosSelected()
    {
        Vector3 eyes = transform.position + Vector3.up * eyeHeight;

        Gizmos.color = new Color(1f, 1f, 0f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, sightRange);

        Gizmos.color = new Color(0f, 0.6f, 1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, hearingRange);

        Gizmos.color = new Color(1f, 0f, 0f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // Cono de visión.
        Gizmos.color = Color.yellow;
        Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
        Gizmos.DrawLine(eyes, eyes + left * sightRange);
        Gizmos.DrawLine(eyes, eyes + right * sightRange);
        Gizmos.DrawLine(eyes, eyes + transform.forward * sightRange);

        if (Application.isPlaying && player != null)
        {
            Gizmos.color = CanSeePlayer() ? Color.green : Color.gray;
            Gizmos.DrawLine(eyes, player.position + Vector3.up * 1.4f);
        }
    }
}
