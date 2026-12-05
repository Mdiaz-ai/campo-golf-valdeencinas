using UnityEngine;

/// <summary>
/// Hoyo con bandera. No usamos un agujero físico en el terreno: cada frame miramos si alguna
/// bola pasa lo bastante cerca y lo bastante despacio, y entonces la "tragamos" con una animación.
/// Si va demasiado rápida, la bola "hace la frontal" y sigue (como en la realidad).
/// </summary>
public class HoleCup : MonoBehaviour
{
    public bool isPractice;
    public string label = "Hoyo";
    public float captureRadius = 0.13f;
    public float maxSinkSpeed = 2.4f;
    public Transform flag;

    float celebrateUntil;

    void Update()
    {
        Vector3 c = transform.position;
        for (int i = GolfBall.Active.Count - 1; i >= 0; i--)
        {
            GolfBall ball = GolfBall.Active[i];
            if (ball == null || ball.IsHeld || ball.IsSinking) continue;
            if (ball.isPractice != isPractice) continue;
            if (!isPractice && GolfManager.Instance != null && GolfManager.Instance.TargetCupFor(ball) != this) continue;

            Vector3 p = ball.transform.position;
            float dx = p.x - c.x, dz = p.z - c.z;
            if (dx * dx + dz * dz > captureRadius * captureRadius) continue;
            if (Mathf.Abs(p.y - c.y) > 0.25f) continue;

            Rigidbody rb = ball.GetComponent<Rigidbody>();
            if (rb.isKinematic || rb.linearVelocity.magnitude <= maxSinkSpeed) ball.SinkInto(this);
        }

        // La bandera salta un poco al meter la bola.
        if (flag != null)
        {
            float k = Mathf.Clamp01((celebrateUntil - Time.time) / 1.2f);
            flag.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(k * Mathf.PI * 4f)) * 0.25f * k, 0f);
        }
    }

    public void Celebrate() => celebrateUntil = Time.time + 1.2f;
}
