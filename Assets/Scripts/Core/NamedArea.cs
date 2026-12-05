using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zona con nombre (Recepción, Bar Hoyo 19, Hoyo 1...). La interfaz la usa para responder
/// "¿dónde estoy?". Si hay varias que contienen al jugador, gana la más pequeña
/// (una sala dentro de la casa club gana a "Casa club").
/// </summary>
public class NamedArea : MonoBehaviour
{
    public string areaName = "Zona";
    [Tooltip("Subtítulo opcional, p. ej. «Casa club»")]
    public string group = "";
    public Vector3 size = new Vector3(10f, 6f, 10f);
    [Tooltip("Al aire libre: la interfaz añade la superficie que pisas (calle, green...)")]
    public bool outdoor = true;

    static readonly List<NamedArea> All = new List<NamedArea>();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    float Volume => size.x * size.y * size.z;

    public bool Contains(Vector3 p)
    {
        Vector3 local = Quaternion.Inverse(transform.rotation) * (p - transform.position);
        return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
    }

    public static NamedArea Find(Vector3 p)
    {
        NamedArea best = null;
        foreach (NamedArea a in All)
            if (a.Contains(p) && (best == null || a.Volume < best.Volume)) best = a;
        return best;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.5f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
