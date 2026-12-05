using UnityEngine;

/// <summary>
/// Carrito de golf conducible. No usa el motor de física de ruedas (WheelCollider) porque
/// para un carrito a 20 km/h es más fácil de controlar a mano:
///  - Velocidad con aceleración y frenada (otra envolvente, como al andar).
///  - Giro proporcional a la velocidad (un coche parado no gira sobre sí mismo).
///  - Antes de moverse lanza un BoxCast en la dirección de avance: si va a chocar, se para.
///  - Cuatro rayos hacia abajo (uno por rueda) para pegarse al terreno e inclinarse con él.
/// El jugador va "sentado" en el asiento del conductor (Seat con cart = este carrito).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GolfCart : MonoBehaviour
{
    public float maxSpeed = 6f;          // m/s (~22 km/h)
    public float reverseSpeed = 2.5f;
    public float acceleration = 3.5f;
    public float brake = 7f;
    public float turnRate = 70f;         // grados/s a máxima velocidad
    public Transform[] wheels;
    public float wheelRadius = 0.22f;
    public Vector3 halfExtents = new Vector3(0.65f, 0.5f, 1.25f);

    float speed;
    bool hasDriver;
    AudioSource engine;
    Vector3[] wheelLocal;
    const int GroundMask = ~((1 << Layers.Player) | (1 << Layers.Ball) | (1 << Layers.MapOnly));

    public float Speed => speed;

    void Awake()
    {
        engine = GetComponent<AudioSource>();
        engine.loop = true;
        engine.spatialBlend = 1f;
        engine.minDistance = 2f;
        engine.maxDistance = 20f;
        engine.rolloffMode = AudioRolloffMode.Linear;
        engine.volume = 0f;
        engine.dopplerLevel = 0f;
        engine.playOnAwake = false;
        wheelLocal = new Vector3[wheels != null ? wheels.Length : 0];
        for (int i = 0; i < wheelLocal.Length; i++) wheelLocal[i] = wheels[i].localPosition;
    }

    public void SetDriver(bool on)
    {
        hasDriver = on;
        if (on)
        {
            if (engine.clip == null) engine.clip = GameAudio.Get(GameAudio.Loop.Engine);
            if (!engine.isPlaying) engine.Play();
            GameAudio.Play(GameAudio.Sfx.Click, transform.position, 0.7f, 0.6f);
        }
    }

    /// <summary>
    /// Lo llama el jugador cada frame mientras conduce. input.y = acelerar/frenar, input.x = girar.
    /// Devuelve cuántos grados ha girado el carrito (para girar también la vista del jugador).
    /// </summary>
    public float Drive(Vector2 input, float dt)
    {
        float target = input.y > 0.1f ? maxSpeed * input.y : input.y < -0.1f ? -reverseSpeed : 0f;
        bool braking = Mathf.Abs(target) < Mathf.Abs(speed) || Mathf.Sign(target) != Mathf.Sign(speed);
        speed = Mathf.MoveTowards(speed, target, (braking ? brake : acceleration) * dt);

        // Giro: proporcional a la velocidad (y al revés en marcha atrás)
        float steer = input.x * turnRate * Mathf.Clamp(speed / maxSpeed * 1.6f, -1f, 1f) * dt;
        transform.rotation = Quaternion.AngleAxis(steer, Vector3.up) * transform.rotation;

        // ¿Hay algo delante? (BoxCast desde el centro del carrito)
        Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 move = fwd * speed * dt;
        Vector3 center = transform.position + Vector3.up * (halfExtents.y + 0.35f);
        if (move.sqrMagnitude > 1e-6f &&
            Physics.BoxCast(center, halfExtents * 0.95f, move.normalized, out RaycastHit hit, Quaternion.LookRotation(fwd), move.magnitude + 0.05f, GroundMask, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(transform) && hit.normal.y < 0.6f)
        {
            if (Mathf.Abs(speed) > 2.5f)
            {
                GameAudio.Play(GameAudio.Sfx.Bounce, hit.point, 1f, 0.6f);
                FirstPersonController.Instance?.AddShake(0.35f);
            }
            speed = 0f;
            move = Vector3.zero;
        }
        transform.position += move;
        StickToGround();
        SpinWheels(speed * dt);

        if (engine != null)
        {
            float k = Mathf.Abs(speed) / maxSpeed;
            engine.volume = 0.12f + 0.35f * k;
            engine.pitch = 0.6f + 0.7f * k;
        }
        return steer;
    }

    void Update()
    {
        if (hasDriver) return;
        // Sin conductor: frena solo y el motor se apaga.
        if (Mathf.Abs(speed) > 0.01f)
        {
            speed = Mathf.MoveTowards(speed, 0f, brake * Time.deltaTime);
            transform.position += transform.forward * speed * Time.deltaTime;
            StickToGround();
        }
        if (engine != null && engine.isPlaying)
        {
            engine.volume = Mathf.MoveTowards(engine.volume, 0f, Time.deltaTime * 0.5f);
            if (engine.volume <= 0.001f) engine.Stop();
        }
    }

    /// <summary>Un rayo por esquina: la altura media sitúa el carrito y la diferencia lo inclina.</summary>
    void StickToGround()
    {
        float hx = halfExtents.x * 0.9f, hz = halfExtents.z * 0.85f;
        Vector3 flatFwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);
        Vector3 p = transform.position;
        float Ground(Vector3 offset)
        {
            Vector3 o = p + offset + Vector3.up * 1.5f;
            foreach (RaycastHit h in Physics.RaycastAll(o, Vector3.down, 4f, GroundMask, QueryTriggerInteraction.Ignore))
                if (!h.collider.transform.IsChildOf(transform)) return h.point.y;
            return p.y;
        }
        float fl = Ground(flatFwd * hz - flatRight * hx), fr = Ground(flatFwd * hz + flatRight * hx);
        float bl = Ground(-flatFwd * hz - flatRight * hx), br = Ground(-flatFwd * hz + flatRight * hx);
        float y = (fl + fr + bl + br) * 0.25f;
        float pitch = Mathf.Atan2(((bl + br) - (fl + fr)) * 0.5f, hz * 2f) * Mathf.Rad2Deg;
        float roll = Mathf.Atan2(((fl + bl) - (fr + br)) * 0.5f, hx * 2f) * Mathf.Rad2Deg;
        transform.position = new Vector3(p.x, y, p.z);
        Quaternion target = Quaternion.LookRotation(flatFwd) * Quaternion.Euler(pitch, 0f, roll);
        transform.rotation = Quaternion.Slerp(transform.rotation, target, 0.25f);
    }

    void SpinWheels(float distance)
    {
        if (wheels == null) return;
        float deg = distance / (2f * Mathf.PI * wheelRadius) * 360f;
        foreach (Transform w in wheels)
            if (w != null) w.Rotate(Vector3.right, deg, Space.Self);
    }
}
