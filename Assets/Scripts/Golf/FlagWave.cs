using UnityEngine;

/// <summary>Ondea una bandera girándola alrededor del mástil con un cuaternión y un seno.</summary>
public class FlagWave : MonoBehaviour
{
    public float amplitude = 14f;
    public float speed = 2.2f;
    public float phase;

    Quaternion baseRotation;

    void Start()
    {
        baseRotation = transform.localRotation;
        if (phase == 0f) phase = Random.Range(0f, 10f);
    }

    void Update()
    {
        float t = Time.time * speed + phase;
        float yaw = Mathf.Sin(t) * amplitude + Mathf.Sin(t * 2.7f) * amplitude * 0.3f;
        transform.localRotation = baseRotation * Quaternion.AngleAxis(yaw, Vector3.up);
    }
}
