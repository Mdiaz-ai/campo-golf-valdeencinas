using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Locomoción en primera persona: caminar de forma continua (WASD) con CharacterController
/// y el Input System nuevo. Las rotaciones se hacen con cuaterniones (yaw en el cuerpo,
/// pitch en la cámara) para no mezclar ángulos de Euler.
///
/// "Game feel" (tema 6.2):
///  - Envolvente ADSR: el jugador acelera (ataque) y frena (liberación) en unas décimas,
///    en vez de arrancar y parar en seco.
///  - Coyote time y jump buffer: el juego interpreta la intención, no el input literal.
///  - Hitstop y temblor de cámara al golpear la bola (el temblor se puede desactivar).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public static FirstPersonController Instance { get; private set; }

    [Header("Referencias")]
    public Transform cameraPivot;

    [Header("Movimiento")]
    public float walkSpeed = 4.2f;
    public float sprintSpeed = 7.5f;
    [Tooltip("Segundos hasta alcanzar la velocidad (ataque)")]
    public float attackTime = 0.15f;
    [Tooltip("Segundos hasta pararse (liberación)")]
    public float releaseTime = 0.1f;
    [Range(0f, 1f)] public float airControl = 0.35f;
    public float jumpHeight = 1.0f;
    public float gravity = -20f;
    public float coyoteTime = 0.12f;
    public float jumpBuffer = 0.12f;

    [Header("Cámara")]
    public float minPitch = -85f;
    public float maxPitch = 85f;

    public static bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;

    /// <summary>Frame en el que se capturó el ratón (para que ese clic no cuente como golpe).</summary>
    public static int LastLockFrame { get; private set; } = -1;

    public float Yaw => yaw;
    public Vector3 HorizontalVelocity => planarVelocity;

    CharacterController controller;
    float yaw, pitch;
    float verticalSpeed;
    Vector3 planarVelocity;
    float lastGroundedTime = -10f, lastJumpPressTime = -10f;

    // Juice
    float trauma;          // 0..1, se reduce con el tiempo
    float kickPitch;       // retroceso de la cámara
    float hitStopUntil;    // tiempo real hasta el que dura el hitstop

    void Awake()
    {
        Instance = this;
        controller = GetComponent<CharacterController>();
        GameInput.Init();
        yaw = transform.eulerAngles.y;
    }

    void Start() => SetCursorLocked(true);

    public static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
        if (locked) LastLockFrame = Time.frameCount;
    }

    // ---------- Sentarse / conducir ----------
    public Seat CurrentSeat { get; private set; }
    const float StandingEye = 1.65f;   // altura de CameraPivot sobre los pies

    /// <summary>Se sienta en el asiento: desactiva el CharacterController y pega el cuerpo al asiento.</summary>
    public void Sit(Seat seat)
    {
        if (seat == null || CurrentSeat != null) return;
        CurrentSeat = seat;
        controller.enabled = false;
        planarVelocity = Vector3.zero;
        verticalSpeed = 0f;
        yaw = seat.SitRotation.eulerAngles.y;
        pitch = Mathf.Clamp(pitch, -20f, 20f);
        FollowSeat();
        GameAudio.Play(GameAudio.Sfx.Sit, seat.SitPosition, 0.7f);
        if (seat.cart != null) seat.cart.SetDriver(true);
        HUD.Instance?.Toast(seat.SeatedHint, 3f);
    }

    public void StandUp()
    {
        Seat seat = CurrentSeat;
        if (seat == null) return;
        CurrentSeat = null;
        if (seat.cart != null) seat.cart.SetDriver(false);
        Vector3 feet = seat.StandPosition;
        // Busca el suelo bajo el punto de levantarse
        if (Physics.Raycast(feet + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 4f, ~(Layers.PlayerBlockerMask | (1 << Layers.Player)), QueryTriggerInteraction.Ignore))
            feet = hit.point;
        transform.position = feet + Vector3.up * 0.05f;
        controller.enabled = true;
        GameAudio.Play(GameAudio.Sfx.Sit, feet, 0.4f, 1.3f);
    }

    void FollowSeat()
    {
        Vector3 eye = CurrentSeat.SitPosition + Vector3.up * Seat.EyeAboveSeat;
        transform.position = eye - Vector3.up * StandingEye;
    }

    /// <summary>Sentado: solo se mira. Si es un carrito, WASD lo conduce y el giro del carrito arrastra tu vista.</summary>
    void UpdateSeated(bool active, float dt)
    {
        Vector2 input = active ? GameInput.Move.ReadValue<Vector2>() : Vector2.zero;
        bool leave = active && (GameInput.Jump.WasPressedThisFrame() || (CurrentSeat.cart == null && input.sqrMagnitude > 0.2f));
        if (CurrentSeat.cart != null)
            yaw += CurrentSeat.cart.Drive(input, dt);
        transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up);
        FollowSeat();
        if (leave) StandUp();
    }

    void Update()
    {
        UpdateHitStop();

        if (GameInput.Pause.WasPressedThisFrame())
            SetCursorLocked(!IsCursorLocked);
        else if (!IsCursorLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                 && (HUD.Instance == null || !HUD.Instance.PointerOverUI))
            SetCursorLocked(true);

        bool active = IsCursorLocked;
        float dt = Time.deltaTime;

        // --- Mirar ---
        if (active)
        {
            Vector2 look = GameInput.Look.ReadValue<Vector2>() * GameSettings.Sensitivity;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, minPitch, maxPitch);
        }
        if (CurrentSeat != null)
        {
            UpdateSeated(active, dt);
            ApplyCamera(dt);
            return;
        }
        transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up);
        ApplyCamera(dt);

        // --- Andar (envolvente ADSR) ---
        Vector2 input = active ? GameInput.Move.ReadValue<Vector2>() : Vector2.zero;
        Vector3 wish = transform.right * input.x + transform.forward * input.y;
        if (wish.sqrMagnitude > 1f) wish.Normalize();
        float speed = active && GameInput.Sprint.IsPressed() ? sprintSpeed : walkSpeed;
        Vector3 target = wish * speed;

        bool grounded = controller.isGrounded;
        bool speedingUp = target.sqrMagnitude > planarVelocity.sqrMagnitude;
        float rate = speed / Mathf.Max(0.01f, speedingUp ? attackTime : releaseTime);
        if (!grounded) rate *= airControl;
        planarVelocity = Vector3.MoveTowards(planarVelocity, target, rate * dt);

        // --- Gravedad y salto (coyote time + jump buffer) ---
        if (grounded)
        {
            lastGroundedTime = Time.time;
            if (verticalSpeed < 0f) verticalSpeed = -2f;
        }
        if (active && GameInput.Jump.WasPressedThisFrame()) lastJumpPressTime = Time.time;

        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        bool wantsJump = Time.time - lastJumpPressTime <= jumpBuffer;
        if (canJump && wantsJump && verticalSpeed <= 0f)
        {
            verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * gravity);
            lastGroundedTime = lastJumpPressTime = -10f;
        }
        verticalSpeed += gravity * dt;

        controller.Move((planarVelocity + Vector3.up * verticalSpeed) * dt);
    }

    void ApplyCamera(float dt)
    {
        if (cameraPivot == null) return;

        trauma = Mathf.Max(0f, trauma - 1.6f * Time.unscaledDeltaTime);
        kickPitch = Mathf.Lerp(kickPitch, 0f, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));

        Quaternion shake = Quaternion.identity;
        if (GameSettings.ScreenShake && trauma > 0f)
        {
            float s = trauma * trauma, t = Time.unscaledTime * 25f;
            shake = Quaternion.Euler(
                (Mathf.PerlinNoise(t, 0.1f) - 0.5f) * 6f * s,
                (Mathf.PerlinNoise(0.3f, t) - 0.5f) * 6f * s,
                (Mathf.PerlinNoise(t, t) - 0.5f) * 4f * s);
        }
        float kick = GameSettings.ScreenShake ? kickPitch : 0f;
        cameraPivot.localRotation = Quaternion.AngleAxis(pitch - kick, Vector3.right) * shake;
    }

    // ---------- Juice ----------

    /// <summary>Temblor de cámara (0..1). Se ignora si el jugador lo ha desactivado.</summary>
    public void AddShake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

    /// <summary>Pequeño retroceso de la cámara hacia arriba (grados).</summary>
    public void Kick(float degrees) => kickPitch += degrees;

    /// <summary>Congela el juego unos milisegundos para dar peso al impacto.</summary>
    public void HitStop(float seconds)
    {
        hitStopUntil = Time.unscaledTime + seconds;
        Time.timeScale = 0.05f;
    }

    void UpdateHitStop()
    {
        if (hitStopUntil > 0f && Time.unscaledTime >= hitStopUntil)
        {
            hitStopUntil = 0f;
            Time.timeScale = 1f;
        }
    }

    /// <summary>Teletransporta al jugador (pies en 'feet') mirando hacia 'yawDeg'.</summary>
    public void TeleportTo(Vector3 feet, float yawDeg, float pitchDeg = 0f)
    {
        if (CurrentSeat != null && CurrentSeat.cart != null) CurrentSeat.cart.SetDriver(false);
        CurrentSeat = null;
        controller.enabled = false;
        transform.position = feet + Vector3.up * 0.05f;
        controller.enabled = true;
        yaw = yawDeg;
        pitch = Mathf.Clamp(pitchDeg, minPitch, maxPitch);
        verticalSpeed = 0f;
        planarVelocity = Vector3.zero;
        transform.rotation = Quaternion.AngleAxis(yaw, Vector3.up);
    }
}
