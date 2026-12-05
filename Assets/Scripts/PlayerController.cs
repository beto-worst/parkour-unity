using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// CharacterController-based movement: walk, run, jump, with a stamina system.
/// Also rides MovingPlatforms by applying their per-frame delta.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 4f;
    public float runSpeed = 8f;
    public float jumpHeight = 1.6f;
    public float gravity = -22f;
    public float rotationSpeed = 12f;

    [Header("Stamina")]
    public float maxStamina = 100f;
    public float runDrainPerSecond = 18f;
    public float jumpCost = 15f;
    public float regenPerSecond = 22f;
    public float regenDelay = 0.8f;
    [Tooltip("When fully drained, stamina must recover to this before running again.")]
    public float exhaustionRecoveryThreshold = 20f;

    [Header("References")]
    public Transform cameraTransform;

    [Header("Audio")]
    public AudioClip jumpSound;

    public float Stamina { get; private set; }
    public bool IsRunning { get; private set; }

    CharacterController controller;
    float verticalVelocity;
    float regenTimer;
    bool exhausted;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        Stamina = maxStamina;
    }

    void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
            return;

        RideMovingPlatform();

        Vector2 moveInput = ReadMoveInput();
        bool wantsRun = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;

        // Camera-relative move direction on the ground plane.
        Vector3 moveDir = Vector3.zero;
        if (cameraTransform != null && moveInput.sqrMagnitude > 0.01f)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            moveDir = (fwd * moveInput.y + right * moveInput.x).normalized;
        }

        UpdateStamina(wantsRun, moveDir.sqrMagnitude > 0.01f);

        IsRunning = wantsRun && !exhausted && moveDir.sqrMagnitude > 0.01f;
        float speed = IsRunning ? runSpeed : walkSpeed;

        // Jump + gravity.
        if (controller.isGrounded)
        {
            verticalVelocity = -2f;
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame && Stamina >= jumpCost)
            {
                verticalVelocity = Mathf.Sqrt(2f * -gravity * jumpHeight);
                Stamina -= jumpCost;
                regenTimer = 0f;
                if (jumpSound != null)
                    AudioSource.PlayClipAtPoint(jumpSound, transform.position, 0.7f);
            }
        }
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 motion = moveDir * speed;
        motion.y = verticalVelocity;
        controller.Move(motion * Time.deltaTime);

        // Acaba de tocar el piso después de estar en el aire: humo en el piso.
        bool groundedNow = controller.isGrounded;
        if (groundedNow && !wasGrounded)
        {
            float fallSpeed = -Mathf.Min(verticalVelocity, lastAirVelocity);
            if (fallSpeed > landingDustSpeed)
                VFX.LandingDust(transform.position, Mathf.InverseLerp(landingDustSpeed, 18f, fallSpeed));
        }
        wasGrounded = groundedNow;
        if (!groundedNow) lastAirVelocity = verticalVelocity;
        else lastAirVelocity = 0f;

        // Al disparar, mira hacia la cámara un momento; si no, mira hacia donde camina.
        if (Time.time < aimUntil && cameraTransform != null)
        {
            transform.rotation = CameraYaw();
        }
        else if (moveDir.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.deltaTime);
        }
    }

    void UpdateStamina(bool wantsRun, bool isMoving)
    {
        bool draining = wantsRun && isMoving && !exhausted && controller.isGrounded;
        if (draining)
        {
            Stamina -= runDrainPerSecond * Time.deltaTime;
            regenTimer = 0f;
            if (Stamina <= 0f)
            {
                Stamina = 0f;
                exhausted = true;
            }
        }
        else
        {
            regenTimer += Time.deltaTime;
            if (regenTimer >= regenDelay)
                Stamina = Mathf.Min(maxStamina, Stamina + regenPerSecond * Time.deltaTime);
        }

        if (exhausted && Stamina >= exhaustionRecoveryThreshold)
            exhausted = false;
    }

    void RideMovingPlatform()
    {
        if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.2f))
        {
            MovingPlatform platform = hit.collider.GetComponentInParent<MovingPlatform>();
            if (platform != null && platform.FrameDelta.sqrMagnitude > 0f)
                controller.Move(platform.FrameDelta);
        }
    }

    Vector2 ReadMoveInput()
    {
        if (Keyboard.current == null) return Vector2.zero;
        Vector2 input = Vector2.zero;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
        return Vector2.ClampMagnitude(input, 1f);
    }

    float aimUntil;

    [Header("Polvo al caer")]
    [Tooltip("Velocidad de caída mínima para que salga humo en el piso.")]
    public float landingDustSpeed = 5f;
    bool wasGrounded = true;
    float lastAirVelocity;

    /// <summary>Lo usa la pistola: gira al jugador hacia la cámara y lo mantiene así un momento.</summary>
    public void FaceCameraNow(float holdTime)
    {
        if (cameraTransform == null) return;
        transform.rotation = CameraYaw();
        aimUntil = Time.time + holdTime;
    }

    Quaternion CameraYaw()
    {
        Vector3 fwd = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
        return fwd.sqrMagnitude > 0.001f ? Quaternion.LookRotation(fwd.normalized) : transform.rotation;
    }

    /// <summary>Used by the save system to restore state.</summary>
    public void SetStamina(float value) => Stamina = Mathf.Clamp(value, 0f, maxStamina);

    /// <summary>Safely teleport a CharacterController (must be disabled during the move).</summary>
    public void Teleport(Vector3 position, float yRotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yRotation, 0f));
        controller.enabled = true;
        verticalVelocity = 0f;
    }
}
