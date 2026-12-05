using UnityEngine;

/// <summary>
/// Objeto que se puede coger (E), soltar (E) y lanzar (clic).
/// Mientras se sujeta sigue siendo un Rigidbody dinámico: lo movemos con velocidad hacia el
/// punto de agarre, así choca con las paredes en vez de atravesarlas.
/// GolfBall hereda de esta clase y sobrescribe (override) parte del comportamiento.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Grabbable : MonoBehaviour, IInteractable
{
    public string displayName = "objeto";
    public float throwSpeed = 9f;
    [Range(0.05f, 1f)] public float followStrength = 0.5f;

    /// <summary>Dispensador (pool) al que pertenece, si viene de uno.</summary>
    [HideInInspector] public ItemDispenser owner;

    public bool IsHeld { get; private set; }

    protected Rigidbody rb;
    Transform holdPoint;
    Collider[] colliders;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
    }

    // ---------- IInteractable ----------
    public virtual string Prompt => $"E: coger {displayName}";
    public virtual bool CanInteract(PlayerInteractor player) => !IsHeld && player.Held == null;
    public virtual void Interact(PlayerInteractor player) => player.Grab(this);

    // ---------- Agarre ----------
    public virtual void OnGrabbed(PlayerInteractor player)
    {
        IsHeld = true;
        holdPoint = player.holdPoint;
        rb.isKinematic = false;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        SetIgnorePlayer(player, true);
    }

    public virtual void OnReleased(PlayerInteractor player, Vector3 velocity)
    {
        IsHeld = false;
        holdPoint = null;
        rb.useGravity = true;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Vector3.zero;
        SetIgnorePlayer(player, false);
    }

    public bool IsTooFarFrom(Transform hold) => (rb.position - hold.position).sqrMagnitude > 2.5f * 2.5f;

    /// <summary>Recoloca el objeto (lo usan los pools al reciclarlo).</summary>
    public virtual void ResetAt(Vector3 position, Quaternion rotation)
    {
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.position = position;
        rb.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    void SetIgnorePlayer(PlayerInteractor player, bool ignore)
    {
        if (player.Body == null) return;
        foreach (Collider c in colliders)
            if (c != null) Physics.IgnoreCollision(c, player.Body, ignore);
    }

    protected virtual void FixedUpdate()
    {
        if (!IsHeld || holdPoint == null) return;

        Vector3 toTarget = holdPoint.position - rb.position;
        rb.linearVelocity = Vector3.ClampMagnitude(toTarget / Time.fixedDeltaTime * followStrength, 25f);
        rb.angularVelocity = Vector3.zero;
        // Interpolación esférica entre cuaterniones: giro suave hacia la orientación de la mano.
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, holdPoint.rotation, 10f * Time.fixedDeltaTime));
    }
}
