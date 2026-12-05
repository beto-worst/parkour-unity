using UnityEngine;

/// <summary>
/// Vida del zombie. Recibe daño de la pistola, parpadea en rojo,
/// muestra una barra de vida encima de la cabeza y muere al llegar a 0.
/// </summary>
public class ZombieHealth : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    public int scoreOnKill = 25;

    [Header("Barra de vida")]
    public Transform healthBarRoot;   // se gira hacia la cámara
    public Transform healthBarFill;   // la parte roja que se encoge
    public float fillWidth = 0.96f;   // ancho de la barra llena

    [Header("Parpadeo al recibir daño")]
    public Color flashColor = new Color(1f, 0.15f, 0.15f);
    public float flashTime = 0.1f;
    [Tooltip("Renderers que NO deben parpadear (por ejemplo, el indicador de estado).")]
    public Renderer[] ignoreFlash;

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    Renderer[] bodyRenderers;
    MaterialPropertyBlock flashBlock;
    MaterialPropertyBlock clearBlock;
    float flashUntil;
    bool flashing;

    void Awake()
    {
        CurrentHealth = maxHealth;
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor("_BaseColor", flashColor);
        flashBlock.SetColor("_Color", flashColor);
        clearBlock = new MaterialPropertyBlock();

        // Solo el cuerpo parpadea, no la barra de vida.
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (healthBarRoot != null && r.transform.IsChildOf(healthBarRoot)) continue;
            if (ignoreFlash != null && System.Array.IndexOf(ignoreFlash, r) >= 0) continue;
            list.Add(r);
        }
        bodyRenderers = list.ToArray();

        UpdateBar();
    }

    void Update()
    {
        if (flashing && Time.time >= flashUntil)
        {
            flashing = false;
            foreach (Renderer r in bodyRenderers)
                if (r != null) r.SetPropertyBlock(clearBlock);
        }
    }

    void LateUpdate()
    {
        // La barra siempre mira a la cámara (billboard).
        if (healthBarRoot != null && Camera.main != null)
            healthBarRoot.rotation = Camera.main.transform.rotation;
    }

    /// <summary>Versión de IDamageable (explosiones y destructibles).</summary>
    public void TakeDamage(float amount, Vector3 point) => TakeDamage(amount);

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        UpdateBar();
        Flash();

        // Si le disparan mientras patrulla, va directo por el jugador.
        Zombie ai = GetComponent<Zombie>();
        if (ai != null) ai.OnDamaged();

        if (CurrentHealth <= 0f)
            Die();
    }

    void Flash()
    {
        flashing = true;
        flashUntil = Time.time + flashTime;
        foreach (Renderer r in bodyRenderers)
            if (r != null) r.SetPropertyBlock(flashBlock);
    }

    void UpdateBar()
    {
        if (healthBarRoot == null || healthBarFill == null) return;

        // Oculta la barra mientras el zombie tiene la vida completa.
        healthBarRoot.gameObject.SetActive(CurrentHealth < maxHealth && CurrentHealth > 0f);

        float pct = maxHealth > 0f ? CurrentHealth / maxHealth : 0f;
        Vector3 scale = healthBarFill.localScale;
        scale.x = fillWidth * pct;
        healthBarFill.localScale = scale;

        // Mantiene la barra pegada a la izquierda mientras se encoge.
        Vector3 pos = healthBarFill.localPosition;
        pos.x = -fillWidth * (1f - pct) * 0.5f;
        healthBarFill.localPosition = pos;
    }

    void Die()
    {
        IsDead = true;
        VFX.ZombieDeath(transform.position + Vector3.up * 1.2f);
        if (GameManager.Instance != null)
            GameManager.Instance.AddScore(scoreOnKill);
        Destroy(gameObject);
    }
}
