using UnityEngine;

/// <summary>
/// Player health, damage with brief invulnerability, death VFX, and a kill plane.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public float invulnerabilityTime = 0.6f;
    public float killPlaneY = -15f;

    public float CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    float lastDamageTime = -999f;

    void Awake()
    {
        CurrentHealth = maxHealth;
    }

    void Update()
    {
        if (!IsDead && transform.position.y < killPlaneY)
            Die();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || Time.time - lastDamageTime < invulnerabilityTime)
            return;

        lastDamageTime = Time.time;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        ScreenFX.Hurt(); // borde rojo de la pantalla
        if (CurrentHealth <= 0f)
            Die();
    }

    /// <summary>Lo usa el botiquín: recupera vida sin pasar del máximo.</summary>
    public void Heal(float amount)
    {
        if (IsDead) return;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
    }

    void Die()
    {
        if (IsDead) return;
        IsDead = true;

        VFX.DeathBurst(transform.position + Vector3.up);

        // Hide the body and stop movement; GameManager shows the death screen.
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = false;
        CharacterController cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        if (GameManager.Instance != null)
            GameManager.Instance.OnPlayerDied();
    }

    /// <summary>Used by the save system to restore state.</summary>
    public void SetHealth(float value) => CurrentHealth = Mathf.Clamp(value, 0f, maxHealth);
}
