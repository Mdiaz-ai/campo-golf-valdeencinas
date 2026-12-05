using UnityEngine;

/// <summary>
/// Asiento: sillas, taburetes, bancos y el carrito de golf.
/// Con E te sientas (la cámara baja a la altura de los ojos sentado y puedes seguir mirando
/// alrededor, beber o hablar). Para levantarte: Espacio, o intentar andar.
/// Si el asiento es el del conductor de un carrito, WASD lo conduce.
/// </summary>
public class Seat : MonoBehaviour, IInteractable
{
    [Tooltip("Punto donde quedan las caderas; su eje Z mira hacia donde miras al sentarte")]
    public Transform sitPoint;
    [Tooltip("Dónde te pones de pie al levantarte (si no, detrás del asiento: delante suele haber una mesa o la barra)")]
    public Transform standPoint;
    public string label = "la silla";
    [Tooltip("Si está puesto, este asiento es el del conductor")]
    public GolfCart cart;
    [Tooltip("Ocupado por un personaje (no te puedes sentar)")]
    public bool occupiedByNpc;

    /// <summary>Altura de los ojos sobre el asiento cuando estás sentado.</summary>
    public const float EyeAboveSeat = 0.72f;

    public bool Occupied => occupiedByNpc || (FirstPersonController.Instance != null && FirstPersonController.Instance.CurrentSeat == this);

    public string Prompt => cart != null ? "E: subirte al carrito y conducir" : $"E: sentarte en {label}";

    public bool CanInteract(PlayerInteractor player)
    {
        var fpc = FirstPersonController.Instance;
        return !Occupied && fpc != null && fpc.CurrentSeat == null;
    }

    public void Interact(PlayerInteractor player) => FirstPersonController.Instance.Sit(this);

    public string SeatedHint => cart != null
        ? "W/S: acelerar y frenar   ·   A/D: girar   ·   Espacio: bajarte"
        : "Espacio o WASD: levantarte";

    public Vector3 SitPosition => (sitPoint != null ? sitPoint : transform).position;
    public Quaternion SitRotation => (sitPoint != null ? sitPoint : transform).rotation;

    public Vector3 StandPosition
    {
        get
        {
            if (standPoint != null) return standPoint.position;
            Transform t = sitPoint != null ? sitPoint : transform;
            Vector3 fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            return t.position - fwd * 0.7f;
        }
    }
}
