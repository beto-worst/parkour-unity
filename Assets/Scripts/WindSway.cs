using UnityEngine;

/// <summary>
/// Vegetación dinámica: se mece con el viento (WindController) y se dobla cuando
/// el jugador pasa cerca, regresando con un pequeño rebote.
/// Va en el pasto, arbustos y copas de los árboles (el pivote debe estar en la base).
/// </summary>
public class WindSway : MonoBehaviour
{
    [Header("Viento")]
    public float amplitude = 5f;        // grados de balanceo
    public float frequency = 1.5f;

    [Header("Reacción al jugador")]
    [Tooltip("0 = no reacciona al jugador.")]
    public float bendRadius = 0f;
    public float bendAngle = 35f;
    public float springStrength = 60f;
    public float springDamping = 7f;

    static Transform player;
    static int lastSearchFrame = -100;

    Quaternion baseLocalRotation;
    float phase;
    float bend, bendVelocity;
    Vector3 bendAxis = Vector3.right;
    bool visible = true;

    void Start()
    {
        baseLocalRotation = transform.localRotation;
        Vector3 p = transform.position;
        phase = p.x * 0.37f + p.z * 0.21f; // cada planta se mueve un poco distinto
    }

    // Solo se anima si está en pantalla (cuando el objeto tiene Renderer).
    void OnBecameVisible() => visible = true;
    void OnBecameInvisible() => visible = false;

    void Update()
    {
        if (!visible) return;
        float dt = Time.deltaTime;
        float t = Time.time;

        // ---- Viento ----
        float s = WindController.Strength;
        Vector3 dir = WindController.Direction;
        float sway = amplitude * (s * 0.7f
                                  + s * 0.6f * Mathf.Sin(t * frequency + phase)
                                  + 0.25f * Mathf.Sin(t * frequency * 2.3f + phase * 1.7f));
        Quaternion wind = Quaternion.AngleAxis(sway, Vector3.Cross(Vector3.up, dir));

        // ---- Empujón del jugador (resorte) ----
        float target = 0f;
        if (bendRadius > 0f)
        {
            FindPlayer();
            if (player != null)
            {
                Vector3 away = transform.position - player.position;
                away.y = 0f;
                float dist = away.magnitude;
                if (dist < bendRadius && dist > 0.001f)
                {
                    target = bendAngle * (1f - dist / bendRadius);
                    bendAxis = Vector3.Cross(Vector3.up, away / dist);
                }
            }
        }
        bendVelocity += (target - bend) * springStrength * dt;
        bendVelocity *= Mathf.Exp(-springDamping * dt);
        bend += bendVelocity * dt;
        Quaternion push = Quaternion.AngleAxis(bend, bendAxis);

        Quaternion parentRot = transform.parent != null ? transform.parent.rotation : Quaternion.identity;
        transform.rotation = push * wind * parentRot * baseLocalRotation;
    }

    static void FindPlayer()
    {
        if (player != null || Time.frameCount - lastSearchFrame < 30) return;
        lastSearchFrame = Time.frameCount;
        PlayerController pc = FindAnyObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;
    }
}
