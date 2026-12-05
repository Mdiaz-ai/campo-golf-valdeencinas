using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Datos de un palo. Es un struct (tipo por valor) como los que vimos en clase.
/// </summary>
public struct ClubSpec
{
    public string name;
    public float loftDegrees;   // ángulo de salida
    public float maxSpeed;      // m/s con la barra al 100 %

    public ClubSpec(string name, float loftDegrees, float maxSpeed)
    {
        this.name = name;
        this.loftDegrees = loftDegrees;
        this.maxSpeed = maxSpeed;
    }
}

/// <summary>
/// Bola de golf. HEREDA de Grabbable (se puede coger, soltar y lanzar) y SOBRESCRIBE parte
/// de su comportamiento: el texto que muestra, qué pasa al cogerla (+1 golpe si es tu bola en juego)
/// y su física (cómo rueda según la superficie).
///
/// Verbo principal del proyecto: GOLPEAR. El mismo input (mantener y soltar el clic)
/// significa cosas distintas según el contexto: salida, calle, rough, bunker o green.
/// </summary>
public class GolfBall : Grabbable
{
    [Header("Golf")]
    [Tooltip("Bolas de prácticas: no cuentan golpes")]
    public bool isPractice;
    public Transform marker;
    public ParticleSystem hitParticles;
    public ParticleSystem splashParticles;

    public static readonly List<GolfBall> Active = new List<GolfBall>();

    // Palo según la superficie (Dictionary + struct, como en los ejemplos de clase).
    static readonly Dictionary<SurfaceType, ClubSpec> Clubs = new Dictionary<SurfaceType, ClubSpec>
    {
        { SurfaceType.Rough,   new ClubSpec("Wedge (rough)", 34f, 19f) },
        { SurfaceType.Fairway, new ClubSpec("Wedge", 32f, 23f) },
        { SurfaceType.Path,    new ClubSpec("Wedge", 32f, 22f) },
        { SurfaceType.Fringe,  new ClubSpec("Putter", 0f, 9f) },
        { SurfaceType.Green,   new ClubSpec("Putter", 0f, 8.5f) },
        { SurfaceType.Bunker,  new ClubSpec("Sand wedge", 50f, 14f) },
        { SurfaceType.Water,   new ClubSpec("-", 0f, 0f) },
    };
    static readonly ClubSpec TeeClub = new ClubSpec("Hierro 9", 30f, 26f);

    // Cuánto frena rodando sobre cada superficie, y cuánta velocidad horizontal conserva al botar.
    static readonly Dictionary<SurfaceType, float> RollDamping = new Dictionary<SurfaceType, float>
    {
        { SurfaceType.Rough, 2.4f }, { SurfaceType.Fairway, 1.0f }, { SurfaceType.Path, 0.8f },
        { SurfaceType.Fringe, 0.9f }, { SurfaceType.Green, 0.55f }, { SurfaceType.Bunker, 5f }, { SurfaceType.Water, 5f }
    };
    static readonly Dictionary<SurfaceType, float> LandingKeep = new Dictionary<SurfaceType, float>
    {
        { SurfaceType.Rough, 0.35f }, { SurfaceType.Fairway, 0.6f }, { SurfaceType.Path, 0.75f },
        { SurfaceType.Fringe, 0.55f }, { SurfaceType.Green, 0.5f }, { SurfaceType.Bunker, 0.05f }, { SurfaceType.Water, 0f }
    };

    public const float Radius = 0.05f;
    public static float WaterLevel = -0.35f;

    public bool IsMoving { get; private set; }
    public bool IsSinking { get; private set; }
    public bool OnTee { get; set; }
    public SurfaceType Surface { get; private set; } = SurfaceType.Fairway;
    public Vector3 LastStrokePosition { get; private set; }

    TrailRenderer trail;
    bool grounded;
    float airTime;
    float restTimer;

    protected override void Awake()
    {
        base.Awake();
        trail = GetComponent<TrailRenderer>();
        rb.maxAngularVelocity = 300f; // si no, Unity limita el giro y la bola "patina" en vez de rodar
        LastStrokePosition = transform.position;
    }

    void OnEnable()
    {
        Active.Add(this);
        IsSinking = false;
        if (marker) marker.gameObject.SetActive(!isPractice);
    }

    void OnDisable()
    {
        Active.Remove(this);
        if (marker) marker.gameObject.SetActive(false);
    }

    // ---------- Información para la interfaz ----------

    public ClubSpec Club => OnTee ? TeeClub : Clubs[Surface];
    public string ClubName => Club.name.ToUpper();
    public bool IsPutt => Club.loftDegrees <= 0.01f;

    public bool CanBeHit =>
        gameObject.activeInHierarchy && !IsHeld && !IsMoving && !IsSinking && Surface != SurfaceType.Water &&
        (isPractice || (GolfManager.Instance != null && GolfManager.Instance.CanPlay(this)));

    public string HitPrompt
    {
        get
        {
            string where = OnTee ? "salida" : SurfaceZone.DisplayName(Surface);
            string dist = "";
            HoleCup cup = GolfManager.Instance != null ? GolfManager.Instance.TargetCupFor(this) : null;
            if (cup != null) dist = $" · {Vector3.Distance(transform.position, cup.transform.position):0} m a bandera";
            return $"Mantén clic: golpear con {Club.name} ({where}){dist}";
        }
    }

    // ---------- Overrides de Grabbable ----------

    public override string Prompt => isPractice ? "E: coger bola de prácticas" : "E: levantar tu bola (+1 golpe de penalidad)";

    public override bool CanInteract(PlayerInteractor player) => !IsMoving && !IsSinking && base.CanInteract(player);

    public override void OnGrabbed(PlayerInteractor player)
    {
        if (!isPractice && GolfManager.Instance != null && GolfManager.Instance.CanPlay(this))
            GolfManager.Instance.Penalty("Bola levantada");
        rb.isKinematic = false;
        OnTee = false;
        base.OnGrabbed(player);
    }

    public override void OnReleased(PlayerInteractor player, Vector3 velocity)
    {
        base.OnReleased(player, velocity);
        StartMoving(true);
    }

    public override void ResetAt(Vector3 position, Quaternion rotation)
    {
        StopAllCoroutines();
        IsSinking = false;
        base.ResetAt(position, rotation);
        if (trail) trail.Clear();
        StartMoving(true);
    }

    /// <summary>Deja la bola quieta en un punto (sobre el tee, o en el sitio del último golpe).</summary>
    public void PlaceAt(Vector3 position, bool onTee)
    {
        ResetAt(position, Quaternion.identity);
        OnTee = onTee;
        if (onTee) Rest();
    }

    // ---------- Golpe ----------

    public void Hit(Vector3 aimDirection, float power, PlayerInteractor player)
    {
        if (!CanBeHit) return;

        ClubSpec club = Club;
        Vector3 flat = Vector3.ProjectOnPlane(aimDirection, Vector3.up);
        if (flat.sqrMagnitude < 1e-4f) flat = player.transform.forward;
        flat.Normalize();

        // Inclinamos la dirección hacia arriba con un cuaternión: giro de -loft grados sobre el eje "derecha".
        Vector3 right = Vector3.Cross(Vector3.up, flat);
        Vector3 launch = Quaternion.AngleAxis(-club.loftDegrees, right) * flat;

        LastStrokePosition = rb.position;
        OnTee = false;
        rb.isKinematic = false;
        rb.linearVelocity = launch * club.maxSpeed * power;
        rb.angularVelocity = Vector3.Cross(Vector3.up, flat) * 20f * power; // efecto de rodadura
        StartMoving(club.loftDegrees > 0f);

        // Feedback (tema 6.2: sonido, hitstop, cámara, partículas).
        bool putt = club.loftDegrees <= 0.01f;
        GameAudio.Play(putt ? GameAudio.Sfx.Putt : GameAudio.Sfx.Hit, transform.position, putt ? 0.8f : 1f, putt ? 1f : 1.1f - 0.2f * power);
        FirstPersonController fpc = FirstPersonController.Instance;
        if (fpc != null && !putt)
        {
            fpc.HitStop(0.04f + 0.05f * power);
            fpc.AddShake(0.15f + 0.3f * power);
            fpc.Kick(1f + 2f * power);
        }
        if (hitParticles != null && !putt)
        {
            hitParticles.transform.SetPositionAndRotation(transform.position, Quaternion.Euler(-90f, 0f, 0f));
            hitParticles.Play();
        }

        if (GolfManager.Instance != null) GolfManager.Instance.OnStroke(this);
    }

    void StartMoving(bool airborne)
    {
        rb.isKinematic = false;
        IsMoving = true;
        restTimer = 0f;
        airTime = airborne ? 0.2f : 0f;
        if (trail) trail.emitting = airborne;
    }

    void Rest()
    {
        IsMoving = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;   // quieta del todo hasta el siguiente golpe
        if (trail) trail.emitting = false;
        if (GolfManager.Instance != null) GolfManager.Instance.OnBallStopped(this);
    }

    // ---------- Física por superficie ----------

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (IsHeld || IsSinking || rb.isKinematic) return;

        Vector3 p = rb.position;
        Surface = SurfaceZone.Sample(p);
        grounded = Physics.Raycast(p, Vector3.down, Radius + 0.06f, ~Layers.BallMask, QueryTriggerInteraction.Ignore);

        if (grounded)
        {
            airTime = 0f;
            rb.linearDamping = RollDamping[Surface];
            rb.angularDamping = RollDamping[Surface];
        }
        else
        {
            airTime += Time.fixedDeltaTime;
            rb.linearDamping = 0.05f;
            rb.angularDamping = 0.05f;
        }

        // Agua y fuera de límites
        if (Surface == SurfaceType.Water && p.y < WaterLevel + 0.2f) { StartCoroutine(Lost("¡Al agua!", true)); return; }
        if (p.y < -15f || (GolfManager.Instance != null && !GolfManager.Instance.InBounds(p))) { StartCoroutine(Lost("Fuera de límites", false)); return; }

        if (trail && trail.emitting && grounded && rb.linearVelocity.magnitude < 4f) trail.emitting = false;

        // ¿Se ha parado?
        if (IsMoving)
        {
            if (grounded && rb.linearVelocity.magnitude < 0.12f) restTimer += Time.fixedDeltaTime;
            else restTimer = 0f;
            if (restTimer > 0.35f) Rest();
        }
    }

    void Update()
    {
        if (marker == null || isPractice) return;
        bool far = Camera.main != null && Vector3.Distance(Camera.main.transform.position, transform.position) > 10f;
        marker.gameObject.SetActive(far && !IsHeld);
        if (far)
        {
            marker.position = transform.position + Vector3.up * (1.6f + 0.25f * Mathf.Sin(Time.time * 3f));
            marker.rotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (IsHeld || IsSinking) return;
        float impact = collision.relativeVelocity.magnitude;
        if (impact > 1.5f) GameAudio.Play(GameAudio.Sfx.Bounce, transform.position, Mathf.Clamp01(impact / 15f));

        // Primer bote tras un vuelo: la hierba "frena" la bola (más en el rough, casi del todo en el bunker).
        if (airTime > 0.15f)
        {
            SurfaceType s = SurfaceZone.Sample(rb.position);
            Vector3 v = rb.linearVelocity;
            float keep = LandingKeep[s];
            rb.linearVelocity = new Vector3(v.x * keep, s == SurfaceType.Bunker ? 0f : v.y, v.z * keep);
            airTime = 0f;
        }
    }

    // ---------- Hoyo, agua, fuera de límites ----------

    public void SinkInto(HoleCup cup)
    {
        if (IsSinking) return;
        StartCoroutine(SinkRoutine(cup));
    }

    IEnumerator SinkRoutine(HoleCup cup)
    {
        IsSinking = true;
        IsMoving = false;
        rb.isKinematic = true;
        if (trail) trail.emitting = false;
        GameAudio.Play(GameAudio.Sfx.Cup, cup.transform.position, 1f);

        Vector3 from = transform.position;
        Vector3 to = cup.transform.position + Vector3.down * 0.09f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
        {
            transform.position = Vector3.Lerp(from, to, t * t);
            yield return null;
        }
        transform.position = to;
        cup.Celebrate();
        if (GolfManager.Instance != null) GolfManager.Instance.OnHoled(this, cup);

        if (isPractice)
        {
            yield return new WaitForSeconds(1.2f);
            Recycle();
        }
    }

    IEnumerator Lost(string reason, bool water)
    {
        IsSinking = true;
        IsMoving = false;
        if (trail) trail.emitting = false;
        if (water)
        {
            GameAudio.Play(GameAudio.Sfx.Splash, transform.position, 1f);
            if (splashParticles != null)
            {
                splashParticles.transform.position = new Vector3(transform.position.x, WaterLevel + 0.02f, transform.position.z);
                splashParticles.Play();
            }
        }
        rb.isKinematic = true;
        yield return new WaitForSeconds(0.6f);

        if (isPractice) { Recycle(); yield break; }
        if (GolfManager.Instance != null) GolfManager.Instance.OnBallLost(this, reason);
    }

    void Recycle()
    {
        if (owner != null) owner.Recycle(this);
        else gameObject.SetActive(false);
    }
}
