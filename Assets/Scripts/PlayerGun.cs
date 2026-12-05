using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Pistola del jugador. Clic izquierdo = disparar, R = recargar.
/// Dispara un rayo desde el centro de la cámara (donde está la mira) y
/// le hace daño a cualquier cosa que tenga ZombieHealth.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerGun : MonoBehaviour
{
    [Header("Munición")]
    public int magazineSize = 12;      // balas por cargador
    public int startReserve = 36;      // balas de reserva al empezar
    public int maxReserve = 120;       // máximo de balas de reserva

    [Header("Disparo")]
    public float damage = 25f;         // 4 tiros matan a un zombie de 100 de vida
    public float fireRate = 0.2f;      // segundos entre disparos
    public float range = 60f;
    public float reloadTime = 1.2f;
    [Tooltip("Los zombies dentro de este radio escuchan el disparo y van a investigar.")]
    public float noiseRadius = 20f;

    [Header("Referencias")]
    public Transform cameraTransform;  // la Main Camera
    public Transform muzzle;           // punta del cañón (de aquí sale el trazo de la bala)
    public Transform gunModel;         // modelo visual de la pistola (para el retroceso)
    public MuzzleFlash muzzleFlash;    // destello en la punta de la pistola

    [Header("Audio (opcional)")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip emptySound;

    public int AmmoInMag { get; private set; }
    public int ReserveAmmo { get; private set; }
    public bool IsReloading { get; private set; }
    public float ReloadProgress => IsReloading ? 1f - Mathf.Clamp01((reloadEndTime - Time.time) / reloadTime) : 0f;

    PlayerController playerController;
    PlayerHealth playerHealth;
    float nextShotTime;
    float reloadEndTime;
    Vector3 gunRestPosition;
    float recoil;

    void Awake()
    {
        playerController = GetComponent<PlayerController>();
        playerHealth = GetComponent<PlayerHealth>();
        AmmoInMag = magazineSize;
        ReserveAmmo = startReserve;
        if (gunModel != null) gunRestPosition = gunModel.localPosition;
    }

    void Update()
    {
        UpdateRecoil();

        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (playerHealth != null && playerHealth.IsDead) return;

        // Termina la recarga cuando pasa el tiempo.
        if (IsReloading && Time.time >= reloadEndTime)
            FinishReload();

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            StartReload();

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            TryShoot();
    }

    void TryShoot()
    {
        if (IsReloading || Time.time < nextShotTime) return;

        if (AmmoInMag <= 0)
        {
            if (emptySound != null) AudioSource.PlayClipAtPoint(emptySound, transform.position, 0.6f);
            StartReload(); // recarga automática si el cargador está vacío
            return;
        }

        nextShotTime = Time.time + fireRate;
        AmmoInMag--;
        Shoot();
    }

    void Shoot()
    {
        // Gira al personaje hacia donde mira la cámara para que la pistola apunte bien.
        playerController.FaceCameraNow(0.6f);

        Transform cam = cameraTransform != null ? cameraTransform : Camera.main.transform;
        Ray ray = new Ray(cam.position, cam.forward);

        Vector3 hitPoint = ray.GetPoint(range);
        RaycastHit? bestHit = null;

        // RaycastAll para poder ignorar el propio collider del jugador.
        RaycastHit[] hits = Physics.RaycastAll(ray, range, ~0, QueryTriggerInteraction.Ignore);
        float closest = float.MaxValue;
        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue; // no dispararse a sí mismo
            if (h.distance < closest)
            {
                closest = h.distance;
                bestHit = h;
            }
        }

        if (bestHit.HasValue)
        {
            RaycastHit hit = bestHit.Value;
            hitPoint = hit.point;

            ZombieHealth zombie = hit.collider.GetComponentInParent<ZombieHealth>();
            if (zombie != null)
            {
                zombie.TakeDamage(damage);
                VFX.BloodHit(hit.point);
            }
            else
            {
                // Cajas, barriles y puertas destructibles.
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null) target.TakeDamage(damage, hit.point);
                else VFX.HitSpark(hit.point);
            }
        }

        Vector3 muzzlePos = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.3f;
        VFX.MuzzleFlash(muzzlePos);
        if (muzzleFlash != null) muzzleFlash.Play();
        VFX.GunSmoke(muzzlePos);
        VFX.Tracer(muzzlePos, hitPoint);
        recoil = 1f;
        Zombie.AlertNearby(transform.position, noiseRadius);

        if (shootSound != null) AudioSource.PlayClipAtPoint(shootSound, muzzlePos, 0.8f);
    }

    public void StartReload()
    {
        if (IsReloading || AmmoInMag >= magazineSize || ReserveAmmo <= 0) return;
        IsReloading = true;
        reloadEndTime = Time.time + reloadTime;
        if (reloadSound != null) AudioSource.PlayClipAtPoint(reloadSound, transform.position, 0.7f);
    }

    void FinishReload()
    {
        IsReloading = false;
        int needed = magazineSize - AmmoInMag;
        int taken = Mathf.Min(needed, ReserveAmmo);
        AmmoInMag += taken;
        ReserveAmmo -= taken;
    }

    /// <summary>Lo usa el NPC: agrega balas de reserva. Regresa cuántas se agregaron.</summary>
    public int AddAmmo(int amount)
    {
        int before = ReserveAmmo;
        ReserveAmmo = Mathf.Min(maxReserve, ReserveAmmo + amount);
        return ReserveAmmo - before;
    }

    /// <summary>Lo usa el sistema de guardado.</summary>
    public void SetAmmo(int inMag, int reserve)
    {
        IsReloading = false;
        AmmoInMag = Mathf.Clamp(inMag, 0, magazineSize);
        ReserveAmmo = Mathf.Clamp(reserve, 0, maxReserve);
    }

    // Pequeño "patadón" hacia atrás de la pistola al disparar.
    void UpdateRecoil()
    {
        if (gunModel == null) return;
        recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 8f);
        gunModel.localPosition = gunRestPosition + new Vector3(0f, 0.03f, -0.12f) * recoil;
    }
}
