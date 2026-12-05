using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tipo de superficie del campo. El valor numérico es la prioridad:
/// si una bola está a la vez en la calle y en un bunker, manda el bunker.
/// </summary>
public enum SurfaceType
{
    Rough = 0,
    Fairway = 1,
    Path = 2,
    Fringe = 3,
    Green = 4,
    Bunker = 5,
    Water = 6
}

public enum ZoneShape
{
    Ellipse,
    Capsule
}

/// <summary>
/// Zona del campo (calle, green, bunker, lago, camino...). Es solo matemática en el plano XZ:
/// no tiene collider. La usan la bola (para saber cómo rueda) y el script de editor
/// (para pintar el terreno con las mismas formas).
/// </summary>
public class SurfaceZone : MonoBehaviour
{
    public SurfaceType surface = SurfaceType.Fairway;
    public ZoneShape shape = ZoneShape.Ellipse;

    [Header("Elipse (centro = este objeto, gira con su rotación Y)")]
    public Vector2 radii = new Vector2(10f, 8f);

    [Header("Cápsula (de este objeto hasta 'end')")]
    public Vector3 end;
    public float radius = 10f;

    static readonly List<SurfaceZone> All = new List<SurfaceZone>();

    Vector3 center;
    float yaw;

    void OnEnable()
    {
        center = transform.position;
        yaw = transform.eulerAngles.y;
        All.Add(this);
    }

    void OnDisable() => All.Remove(this);

    public bool Contains(Vector3 p, float margin = 0f)
    {
        return shape == ZoneShape.Ellipse
            ? EllipseNorm(center, yaw, radii.x + margin, radii.y + margin, p) <= 1f
            : CapsuleDistance(center, end, p) <= radius + margin;
    }

    /// <summary>Superficie con más prioridad bajo el punto p (Rough si no hay ninguna).</summary>
    public static SurfaceType Sample(Vector3 p)
    {
        SurfaceType best = SurfaceType.Rough;
        for (int i = 0; i < All.Count; i++)
        {
            SurfaceZone z = All[i];
            if (z.surface > best && z.Contains(p)) best = z.surface;
        }
        return best;
    }

    // ---------- Matemática compartida con el editor ----------

    /// <summary>Distancia normalizada a una elipse: &lt;1 dentro, 1 en el borde.</summary>
    public static float EllipseNorm(Vector3 c, float yawDeg, float rx, float rz, Vector3 p)
    {
        // Pasamos el punto al espacio local de la elipse con un cuaternión (giro inverso en Y).
        Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, yawDeg, 0f)) * (p - c);
        float x = local.x / rx;
        float z = local.z / rz;
        return Mathf.Sqrt(x * x + z * z);
    }

    /// <summary>Distancia en XZ de p al segmento a-b.</summary>
    public static float CapsuleDistance(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector2 a2 = new Vector2(a.x, a.z), b2 = new Vector2(b.x, b.z), p2 = new Vector2(p.x, p.z);
        Vector2 ab = b2 - a2;
        float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p2 - a2, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p2, a2 + ab * t);
    }

    public static string DisplayName(SurfaceType s) => s switch
    {
        SurfaceType.Fairway => "calle",
        SurfaceType.Path => "camino",
        SurfaceType.Fringe => "antegreen",
        SurfaceType.Green => "green",
        SurfaceType.Bunker => "bunker",
        SurfaceType.Water => "agua",
        _ => "rough"
    };

    void OnDrawGizmosSelected()
    {
        Gizmos.color = surface switch
        {
            SurfaceType.Green => Color.green,
            SurfaceType.Bunker => Color.yellow,
            SurfaceType.Water => Color.blue,
            _ => Color.white
        };
        if (shape == ZoneShape.Capsule)
        {
            Gizmos.DrawLine(transform.position, end);
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.DrawWireSphere(end, radius);
        }
        else
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f),
                new Vector3(radii.x, 0.01f, radii.y));
            Gizmos.DrawWireSphere(Vector3.zero, 1f);
        }
    }
}
