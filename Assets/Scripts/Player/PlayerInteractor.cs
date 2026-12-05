using UnityEngine;

/// <summary>
/// Lanza un rayo desde el centro de la cámara para saber qué está mirando el jugador.
/// - E: usar el objeto (IInteractable) o soltar lo que lleves en la mano.
/// - Clic izquierdo: lanzar lo que llevas, o mantener sobre una bola para cargar el golpe.
/// El objeto apuntado se resalta y la retícula cambia: la interfaz dice "qué puedo hacer".
/// </summary>
public class PlayerInteractor : MonoBehaviour
{
    public Camera cam;
    public Transform holdPoint;
    public float reach = 3f;
    public float hitReach = 3.5f;
    [Tooltip("Segundos que tarda la barra de potencia en llenarse")]
    public float chargeTime = 1.1f;

    public Grabbable Held { get; private set; }
    public CharacterController Body { get; private set; }

    GolfBall chargingBall;
    float chargeTimer;
    Highlighter highlighter;

    const int RayMask = ~(Layers.PlayerBlockerMask | (1 << Layers.Player));

    void Awake()
    {
        GameInput.Init();
        Body = GetComponent<CharacterController>();
        highlighter = new Highlighter();
        if (cam == null) cam = GetComponentInChildren<Camera>();
    }

    void OnDisable() => highlighter?.Clear();

    void Update()
    {
        HUD hud = HUD.Instance;

        if (Held != null && !Held.gameObject.activeInHierarchy) Held = null;

        if (!FirstPersonController.IsCursorLocked || Time.frameCount == FirstPersonController.LastLockFrame)
        {
            CancelCharge();
            highlighter.Clear();
            if (hud) { hud.SetPrompt(""); hud.SetReticle(ReticleState.Idle); }
            return;
        }

        // Si hay una ficha o un diálogo abierto, E pasa a la siguiente frase o lo cierra.
        if (hud && hud.InfoVisible)
        {
            highlighter.Clear();
            hud.SetReticle(ReticleState.Idle);
            if (GameInput.Interact.WasPressedThisFrame()) hud.AdvanceInfo();
            return;
        }

        if (Held != null) { highlighter.Clear(); UpdateHeld(hud); return; }
        if (chargingBall != null) { UpdateCharge(hud); return; }

        // ¿Qué estoy mirando?
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        IInteractable target = null;
        GolfBall ball = null;
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Max(reach, hitReach), RayMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance <= reach) target = hit.collider.GetComponentInParent<IInteractable>();
            ball = hit.collider.GetComponentInParent<GolfBall>();
        }
        // Las bolas son pequeñas: un SphereCast ayuda a apuntarlas (intención frente a input literal).
        if (ball == null && Physics.SphereCast(ray, 0.25f, out RaycastHit ballHit, hitReach, Layers.BallMask, QueryTriggerInteraction.Ignore))
        {
            ball = ballHit.collider.GetComponentInParent<GolfBall>();
            if (target == null && ballHit.distance <= reach) target = ball;
        }

        bool canUse = target != null && target.CanInteract(this);
        bool canHit = ball != null && ball.CanBeHit;

        string prompt = canUse ? target.Prompt : "";
        Seat seat = FirstPersonController.Instance != null ? FirstPersonController.Instance.CurrentSeat : null;
        if (seat != null && string.IsNullOrEmpty(prompt) && !canHit) prompt = seat.SeatedHint;
        if (canHit) prompt = string.IsNullOrEmpty(prompt) ? ball.HitPrompt : prompt + "     ·     " + ball.HitPrompt;

        Component focus = canUse ? target as Component : canHit ? ball : null;
        highlighter.Set(focus != null ? focus.gameObject : null);

        if (hud)
        {
            hud.SetPrompt(prompt);
            hud.SetReticle(canHit ? ReticleState.Ball : canUse ? ReticleState.Interact : ReticleState.Idle);
        }

        if (canUse && GameInput.Interact.WasPressedThisFrame())
        {
            target.Interact(this);
        }
        else if (canHit && GameInput.Fire.WasPressedThisFrame())
        {
            chargingBall = ball;
            chargeTimer = 0f;
        }
    }

    void UpdateCharge(HUD hud)
    {
        if (!chargingBall.CanBeHit || Vector3.Distance(transform.position, chargingBall.transform.position) > hitReach + 1.5f)
        {
            CancelCharge();
            return;
        }

        chargeTimer += Time.deltaTime;
        // PingPong: si te pasas, la barra baja (como en los juegos de golf clásicos).
        float power = Mathf.PingPong(chargeTimer / chargeTime, 1f);
        if (hud)
        {
            hud.SetPower(power, chargingBall.ClubName);
            hud.SetPrompt("Suelta el clic para golpear  ·  la distancia depende de la potencia");
        }

        if (GameInput.Fire.WasReleasedThisFrame())
        {
            chargingBall.Hit(cam.transform.forward, Mathf.Max(power, 0.03f), this);
            CancelCharge();
        }
    }

    void CancelCharge()
    {
        if (chargingBall == null) return;
        chargingBall = null;
        if (HUD.Instance) HUD.Instance.SetPower(-1f, null);
    }

    void UpdateHeld(HUD hud)
    {
        // ¿Estoy mirando algo que acepta lo que llevo? (papelera...)
        IItemReceiver receiver = null;
        Seat seatTarget = null;   // con algo en la mano también te puedes sentar (y beber sentado)
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, reach + 0.5f, RayMask, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(Held.transform))
        {
            receiver = hit.collider.GetComponentInParent<IItemReceiver>();
            if (receiver != null && !receiver.CanReceive(Held)) receiver = null;
            if (receiver == null && hit.distance <= reach)
            {
                seatTarget = hit.collider.GetComponentInParent<Seat>();
                if (seatTarget != null && (seatTarget.cart != null || !seatTarget.CanInteract(this))) seatTarget = null;
            }
        }
        IUsableItem usable = Held as IUsableItem;
        string verb = usable?.UseVerb;

        if (hud)
        {
            string prompt = receiver != null ? receiver.ReceivePrompt(Held)
                          : seatTarget != null ? seatTarget.Prompt
                          : $"E: soltar {Held.displayName}";
            if (!string.IsNullOrEmpty(verb)) prompt += $"     ·     F / clic dcho: {verb}";
            prompt += "     ·     Clic: lanzar";
            hud.SetPrompt(prompt);
            hud.SetReticle(receiver != null ? ReticleState.Interact : ReticleState.Holding);
        }
        if (GameInput.Interact.WasPressedThisFrame())
        {
            if (receiver != null) receiver.Receive(Held, this);
            else if (seatTarget != null) seatTarget.Interact(this);
            else Release(false);
        }
        else if (!string.IsNullOrEmpty(verb) && GameInput.Use.WasPressedThisFrame()) usable.Use(this);
        else if (GameInput.Fire.WasPressedThisFrame()) Release(true);
        else if (Held.IsTooFarFrom(holdPoint)) Release(false); // se ha quedado enganchado en algo
    }

    public void Grab(Grabbable item)
    {
        if (Held != null || item == null) return;
        Held = item;
        item.OnGrabbed(this);
        GameAudio.Play(GameAudio.Sfx.Pickup, item.transform.position, 0.6f);
    }

    public void Release(bool throwIt)
    {
        if (Held == null) return;
        Grabbable item = Held;
        Held = null;
        Vector3 velocity = throwIt ? cam.transform.forward * item.throwSpeed : Vector3.zero;
        item.OnReleased(this, velocity);
    }
}

/// <summary>
/// Resalta el objeto apuntado aclarando su color con un MaterialPropertyBlock
/// (no crea materiales nuevos, así que no "ensucia" los assets).
/// </summary>
public class Highlighter
{
    static readonly int ColorId = Shader.PropertyToID("_Color");
    GameObject current;
    Renderer[] renderers;
    MaterialPropertyBlock block;

    public void Set(GameObject go)
    {
        if (go == current)
        {
            Pulse();
            return;
        }
        Clear();
        current = go;
        if (go == null) return;
        renderers = go.GetComponentsInChildren<Renderer>();
        Pulse();
    }

    void Pulse()
    {
        if (renderers == null) return;
        if (block == null) block = new MaterialPropertyBlock();
        float k = 1.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
        foreach (Renderer r in renderers)
        {
            if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
            Material m = r.sharedMaterial;
            if (m == null || !m.HasProperty(ColorId)) continue;
            Color c = m.GetColor(ColorId);
            Color lit = new Color(Mathf.Min(1f, c.r * k + 0.08f), Mathf.Min(1f, c.g * k + 0.08f), Mathf.Min(1f, c.b * k + 0.02f), c.a);
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, lit);
            r.SetPropertyBlock(block);
        }
    }

    public void Clear()
    {
        if (renderers != null)
            foreach (Renderer r in renderers)
                if (r != null) r.SetPropertyBlock(null);
        renderers = null;
        current = null;
    }
}
