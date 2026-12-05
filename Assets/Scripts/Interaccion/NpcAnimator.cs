using UnityEngine;

/// <summary>
/// Animación procedural de los personajes (sin clips ni Animator: todo con cuaterniones por código).
/// El esqueleto lo monta el editor con pivotes vacíos: caderas, columna, pecho, cuello, cabeza,
/// hombros, codos, muslos y rodillas. Aquí se mueven:
///  - Respiración (pecho), cambio de peso (caderas), parpadeo (párpados) y boca al hablar.
///  - La cabeza sigue a la cámara del jugador si está cerca (con límites, como un cuello real).
///  - Posturas: de pie, camarero (sacando brillo a un vaso), sentado y golfista (swing de práctica).
///  - Gestos puntuales: saludar, servir, bailar.
///  - Si le das con algo (bola, lata...) se tambalea con un muelle amortiguado y se queja.
/// Convención de los pivotes: rotación X negativa = la extremidad va hacia delante;
/// Z negativa abre el brazo izquierdo y Z positiva el derecho.
/// </summary>
public class NpcAnimator : MonoBehaviour
{
    public enum Mode { Stand, Bartender, Sit, Golfer }

    public Mode mode = Mode.Stand;
    [Tooltip("Altura del asiento si está sentado")]
    public float seatHeight = 0.47f;

    [Header("Esqueleto")]
    public Transform hips;
    public Transform spine, chest, neck, head;
    public Transform shoulderL, shoulderR, elbowL, elbowR;
    public Transform thighL, thighR, kneeL, kneeR;

    [Header("Cara")]
    public Transform eyelidL, eyelidR;
    public Transform mouth;
    public Transform browL, browR;

    [Header("Reacciones")]
    public string displayName = "¿?";
    [TextArea(1, 2)] public string[] ouch = { "¡Ay! ¡Cuidado!", "¡Eh! ¿Pero qué haces?", "¡Que eso duele!" };

    public bool Talking { get; set; }

    // Medidas en reposo (las guarda SnapPose en el prefab, que ya viene con la postura aplicada)
    [HideInInspector] public float restHipsY = -1f;
    [HideInInspector] public Vector3 restMouthScale;

    float seed;
    float nextBlink, blinkT = -1f;
    float lookUntil;
    float gestureT = -1f, gestureLen;
    enum Gesture { None, Wave, Serve, Dance }
    Gesture gesture;
    float hitT = -10f;
    Vector3 hitDir;
    int hits;
    float hipsY;
    Vector3 mouthScale;
    Quaternion headRot = Quaternion.identity;
    Transform cam;

    void Awake()
    {
        seed = Random.Range(0f, 100f);
        nextBlink = Time.time + Random.Range(1f, 4f);
        if (hips != null) hipsY = restHipsY > 0f ? restHipsY : hips.localPosition.y;
        if (mouth != null) mouthScale = restMouthScale != Vector3.zero ? restMouthScale : mouth.localScale;
    }

    // ---------- API ----------
    public void LookAtPlayerFor(float seconds) => lookUntil = Mathf.Max(lookUntil, Time.time + seconds);
    public void Wave() => Play(Gesture.Wave, 1.8f);
    public void Serve() => Play(Gesture.Serve, 1.2f);
    public void Dance() => Play(Gesture.Dance, 5f);
    public bool Busy => gesture != Gesture.None;

    void Play(Gesture g, float len)
    {
        gesture = g;
        gestureT = 0f;
        gestureLen = len;
    }

    // ---------- Golpes (física "de sandbox") ----------
    void OnCollisionEnter(Collision c)
    {
        if (c.rigidbody == null || c.relativeVelocity.magnitude < 3f) return;
        Transform body = hips != null ? hips.parent : transform;
        Vector3 d = Vector3.ProjectOnPlane(-c.relativeVelocity, Vector3.up);
        hitDir = body.InverseTransformDirection(d.sqrMagnitude > 0.01f ? d.normalized : -body.forward);
        hitT = Time.time;
        hits++;
        GameAudio.Play(GameAudio.Sfx.Bounce, c.GetContact(0).point, 0.9f, 0.8f);
        string line = hits == 3 ? "¡Otra más y llamo a seguridad!" : hits > 3 ? "..." : ouch[Random.Range(0, ouch.Length)];
        HUD.Instance?.Toast($"{displayName}: «{line}»", 2.2f);
        LookAtPlayerFor(4f);
    }

    // ---------- Animación ----------
    void LateUpdate() => Animate(Time.deltaTime);

    /// <summary>Lo usa el editor: deja el prefab ya en la postura de su modo (sentado, camarero...).</summary>
    public void SnapPose()
    {
        if (hips != null) hipsY = restHipsY = hips.localPosition.y;
        if (mouth != null) mouthScale = restMouthScale = mouth.localScale;
        for (int i = 0; i < 4; i++) Animate(1f);
        if (chest != null) chest.localScale = Vector3.one;
    }

    void Animate(float dt)
    {
        float t = Time.time + seed;
        if (cam == null && Camera.main != null) cam = Camera.main.transform;

        Quaternion qSpine = Quaternion.identity, qChest = Quaternion.identity, qNeck = Quaternion.identity;
        Quaternion qShL = Quaternion.Euler(0, 0, -6), qShR = Quaternion.Euler(0, 0, 6);
        Quaternion qElL = Quaternion.Euler(-8, 0, 0), qElR = Quaternion.Euler(-8, 0, 0);
        Quaternion qThL = Quaternion.identity, qThR = Quaternion.identity, qKnL = Quaternion.identity, qKnR = Quaternion.identity;
        Vector3 hipsPos = hips != null ? new Vector3(0f, hipsY, 0f) : Vector3.zero;
        Quaternion qHips = Quaternion.identity;

        // --- Postura base ---
        switch (mode)
        {
            case Mode.Stand:
            {
                // Cambio de peso lento de una pierna a otra
                float w = Mathf.Sin(t * 0.35f);
                hipsPos.x = 0.025f * w;
                qHips = Quaternion.Euler(0, 0, 2.5f * w);
                qSpine = Quaternion.Euler(0, 0, -2f * w);
                qThL = Quaternion.Euler(0, 0, -2.5f * w + (w > 0 ? 3f : 0f));
                qThR = Quaternion.Euler(0, 0, -2.5f * w - (w < 0 ? 3f : 0f));
                qKnL = Quaternion.Euler(w > 0.3f ? 6f : 0f, 0, 0);
                qKnR = Quaternion.Euler(w < -0.3f ? 6f : 0f, 0, 0);
                break;
            }
            case Mode.Bartender:
            {
                // Saca brillo a un vaso: brazo derecho delante haciendo círculos, el izquierdo lo sujeta
                float c = t * 4.2f;
                qShR = Quaternion.Euler(-48f + 6f * Mathf.Sin(c), 0, 14f + 6f * Mathf.Cos(c));
                qElR = Quaternion.Euler(-62f, 0, 0);
                qShL = Quaternion.Euler(-42f, 0, -8f);
                qElL = Quaternion.Euler(-70f, 0, 0);
                qSpine = Quaternion.Euler(6f, 0, 0);
                break;
            }
            case Mode.Sit:
            {
                // seatHeight es en metros del mundo; las caderas están en el espacio del cuerpo (que puede ir escalado)
                hipsPos.y = (seatHeight + 0.07f) / Mathf.Max(0.5f, hips != null && hips.parent != null ? hips.parent.lossyScale.y : 1f);
                hipsPos.z = 0.02f;
                qThL = Quaternion.Euler(-88f, 0, -4f);
                qThR = Quaternion.Euler(-88f, 0, 4f);
                float knee = Mathf.Clamp(Mathf.Lerp(88f, 40f, (seatHeight - 0.47f) / 0.3f), 40f, 95f);
                qKnL = Quaternion.Euler(knee, 0, 0);
                qKnR = Quaternion.Euler(knee + 4f, 0, 0);
                // Brazos apoyados sobre la mesa/rodillas
                qShL = Quaternion.Euler(-35f, 0, -6f);
                qShR = Quaternion.Euler(-35f, 0, 6f);
                qElL = Quaternion.Euler(-45f, 0, 0);
                qElR = Quaternion.Euler(-45f, 0, 0);
                qSpine = Quaternion.Euler(4f, 0, 0);
                break;
            }
            case Mode.Golfer:
            {
                // Cada 7 s un swing de práctica: backswing, impacto y finish
                float cyc = Mathf.Repeat(t, 7f);
                float swing = cyc < 1.2f ? Mathf.Sin(cyc / 1.2f * Mathf.PI) : 0f;           // 0..1..0 backswing
                float through = cyc >= 1.2f && cyc < 2.4f ? Mathf.Sin((cyc - 1.2f) / 1.2f * Mathf.PI) : 0f;
                float twist = 55f * swing - 70f * through;
                qSpine = Quaternion.Euler(18f, twist * 0.4f, 0);
                qChest = Quaternion.Euler(0, twist * 0.6f, 0);
                qShL = Quaternion.Euler(-55f - 50f * swing - 40f * through, 0, 18f + 30f * swing);
                qShR = Quaternion.Euler(-55f - 50f * swing - 40f * through, 0, -18f - 30f * through);
                qElL = Quaternion.Euler(-5f, 0, 0);
                qElR = Quaternion.Euler(-20f, 0, 0);
                qThL = Quaternion.Euler(-8f, 0, -5f);
                qThR = Quaternion.Euler(-8f, 0, 5f);
                qKnL = qKnR = Quaternion.Euler(14f, 0, 0);
                hipsPos.y = hipsY - 0.03f;
                break;
            }
        }

        // --- Hablar: gestos suaves con los brazos (ruido Perlin) ---
        if (Talking && mode != Mode.Golfer && gesture == Gesture.None)
        {
            float a = Mathf.PerlinNoise(t * 0.9f, 3f), b = Mathf.PerlinNoise(t * 0.8f, 7f);
            if (mode != Mode.Bartender) { qShR = qShR * Quaternion.Euler(-25f * a, 0, 6f * b); qElR = Quaternion.Euler(-35f - 40f * a, 0, 0); }
            qShL = qShL * Quaternion.Euler(-15f * b, 0, -4f * a);
            qElL = Quaternion.Euler(-20f - 35f * b, 0, 0);
        }

        // --- Gestos puntuales ---
        if (gesture != Gesture.None)
        {
            gestureT += dt;
            float k = Mathf.Clamp01(Mathf.Min(gestureT / 0.25f, (gestureLen - gestureT) / 0.25f));
            switch (gesture)
            {
                case Gesture.Wave:
                    qShR = Quaternion.Slerp(qShR, Quaternion.Euler(-15f, 0, 150f), k);
                    qElR = Quaternion.Slerp(qElR, Quaternion.Euler(0, 0, 25f * Mathf.Sin(gestureT * 12f)), k);
                    break;
                case Gesture.Serve:
                    qShR = Quaternion.Slerp(qShR, Quaternion.Euler(-75f, 0, 5f), k);
                    qElR = Quaternion.Slerp(qElR, Quaternion.Euler(-15f, 0, 0), k);
                    qSpine = Quaternion.Slerp(qSpine, Quaternion.Euler(14f, 0, 0), k);
                    break;
                case Gesture.Dance:
                {
                    float beat = gestureT * Mathf.PI * 2f * 1.9f;
                    float s = Mathf.Sin(beat), c2 = Mathf.Cos(beat * 0.5f);
                    if (mode != Mode.Sit) hipsPos += new Vector3(0.06f * c2, -0.04f * Mathf.Abs(s), 0f) * k;
                    qHips = Quaternion.Slerp(qHips, Quaternion.Euler(0, 20f * c2, 6f * c2), k);
                    qChest = Quaternion.Slerp(qChest, Quaternion.Euler(0, -15f * c2, 0), k);
                    qShL = Quaternion.Slerp(qShL, Quaternion.Euler(-20f, 0, -110f - 40f * s), k);
                    qShR = Quaternion.Slerp(qShR, Quaternion.Euler(-20f, 0, 110f - 40f * s), k);
                    qElL = Quaternion.Slerp(qElL, Quaternion.Euler(0, 0, -50f * s), k);
                    qElR = Quaternion.Slerp(qElR, Quaternion.Euler(0, 0, -50f * s), k);
                    qNeck = Quaternion.Euler(10f * Mathf.Abs(s) * k, 0, 8f * c2 * k);
                    break;
                }
            }
            if (gestureT >= gestureLen) gesture = Gesture.None;
        }

        // --- Golpe: muelle amortiguado (se inclina en la dirección del impacto y vuelve) ---
        float since = Time.time - hitT;
        if (since < 2f)
        {
            float amp = 22f * Mathf.Exp(-3f * since) * Mathf.Cos(9f * since);
            Quaternion tilt = Quaternion.Euler(hitDir.z * amp, 0f, -hitDir.x * amp);
            qSpine = tilt * qSpine;
            float flail = 40f * Mathf.Exp(-4f * since);
            qShL = qShL * Quaternion.Euler(0, 0, -flail);
            qShR = qShR * Quaternion.Euler(0, 0, flail);
        }

        // --- Respiración ---
        float breath = Mathf.Sin(t * (Talking ? 2.4f : 1.7f));
        if (chest != null) chest.localScale = new Vector3(1f + 0.008f * breath, 1f, 1f + 0.018f * breath);
        qChest = qChest * Quaternion.Euler(-1.2f * breath, 0, 0);

        // --- Aplicar ---
        if (hips != null) { hips.localPosition = hipsPos; hips.localRotation = qHips; }
        Set(spine, qSpine, dt); Set(chest, qChest, dt);
        Set(shoulderL, qShL, dt); Set(shoulderR, qShR, dt);
        Set(elbowL, qElL, dt); Set(elbowR, qElR, dt);
        Set(thighL, qThL, dt, true); Set(thighR, qThR, dt, true);
        Set(kneeL, qKnL, dt, true); Set(kneeR, qKnR, dt, true);
        if (neck != null) neck.localRotation = qNeck;

        UpdateHead(t, dt);
        UpdateFace(t, dt);
    }

    static void Set(Transform bone, Quaternion target, float dt, bool snap = false)
    {
        if (bone == null) return;
        bone.localRotation = snap ? target : Quaternion.Slerp(bone.localRotation, target, 1f - Mathf.Exp(-10f * dt));
    }

    void UpdateHead(float t, float dt)
    {
        if (head == null) return;
        // Mirada libre: pequeños movimientos de cabeza
        Quaternion target = Quaternion.Euler(4f * (Mathf.PerlinNoise(t * 0.3f, 1f) - 0.5f), 30f * (Mathf.PerlinNoise(t * 0.2f, 5f) - 0.5f), 0f);
        if (cam != null && head.parent != null)
        {
            Vector3 to = cam.position - head.position;
            bool near = to.sqrMagnitude < 6f * 6f || Time.time < lookUntil || Talking;
            if (near && to.sqrMagnitude < 15f * 15f)
            {
                Vector3 local = head.parent.InverseTransformDirection(to.normalized);
                float yaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg;
                if (Mathf.Abs(yaw) < 110f)
                    target = Quaternion.Euler(Mathf.Clamp(pitch, -25f, 30f), Mathf.Clamp(yaw, -70f, 70f), 0f);
            }
        }
        headRot = Quaternion.Slerp(headRot, target, 1f - Mathf.Exp(-6f * dt));
        head.localRotation = headRot;
    }

    void UpdateFace(float t, float dt)
    {
        // Parpadeo cada 2-5 s (a veces doble)
        if (blinkT < 0f && Time.time >= nextBlink) blinkT = 0f;
        float lid = 0.18f;
        if (blinkT >= 0f)
        {
            blinkT += dt;
            lid = Mathf.Lerp(0.18f, 1f, 1f - Mathf.Abs(blinkT / 0.07f - 1f));
            if (blinkT > 0.14f)
            {
                blinkT = -1f;
                nextBlink = Time.time + (Random.value < 0.15f ? 0.2f : Random.Range(2f, 5f));
            }
        }
        SetLid(eyelidL, lid);
        SetLid(eyelidR, lid);

        if (mouth != null)
        {
            float open = Talking ? Mathf.Clamp01(Mathf.PerlinNoise(t * 9f, 2f) * 1.6f - 0.3f) : 0f;
            mouth.localScale = new Vector3(mouthScale.x * (1f - 0.15f * open), mouthScale.y * (0.35f + 1.9f * open), mouthScale.z);
        }
        float browUp = Talking ? 0.006f * Mathf.PerlinNoise(t * 2f, 9f) : 0f;
        if (Time.time - hitT < 1.5f) browUp = 0.012f;
        if (browL != null) browL.localPosition = new Vector3(browL.localPosition.x, browBaseY(browL) + browUp, browL.localPosition.z);
        if (browR != null) browR.localPosition = new Vector3(browR.localPosition.x, browBaseY(browR) + browUp, browR.localPosition.z);
    }

    float browYL = float.NaN, browYR = float.NaN;
    float browBaseY(Transform b)
    {
        if (b == browL) { if (float.IsNaN(browYL)) browYL = b.localPosition.y; return browYL; }
        if (float.IsNaN(browYR)) browYR = b.localPosition.y;
        return browYR;
    }

    static void SetLid(Transform lid, float k)
    {
        if (lid == null) return;
        Vector3 s = lid.localScale;
        lid.localScale = new Vector3(s.x, k, s.z);
    }
}
