using UnityEngine;

/// <summary>
/// Puerta con bisagra. Gira con Quaternion.RotateTowards hacia el ángulo objetivo y siempre
/// se abre hacia el lado contrario al jugador (empujando). También sirve para taquillas.
/// </summary>
public class Door : MonoBehaviour, IInteractable
{
    [Tooltip("Objeto que gira (la bisagra). Si está vacío, este mismo.")]
    public Transform hinge;
    public string label = "puerta";
    public float openAngle = 100f;
    public float speed = 220f;   // grados por segundo
    public bool locked;
    [TextArea] public string lockedMessage = "Está cerrada con llave.";

    public bool IsOpen { get; private set; }

    Quaternion closedRotation;
    Quaternion targetRotation;

    void Awake()
    {
        if (hinge == null) hinge = transform;
        closedRotation = hinge.localRotation;
        targetRotation = closedRotation;
    }

    public string Prompt => locked ? $"E: intentar abrir {label}" : $"E: {(IsOpen ? "cerrar" : "abrir")} {label}";
    public bool CanInteract(PlayerInteractor player) => true;

    public void Interact(PlayerInteractor player)
    {
        if (locked)
        {
            HUD.Instance?.Toast(lockedMessage, 2.5f);
            GameAudio.Play(GameAudio.Sfx.Click, hinge.position, 0.7f, 0.6f);
            return;
        }

        IsOpen = !IsOpen;
        if (IsOpen)
        {
            // ¿Desde qué lado está el jugador? Abrimos hacia el otro.
            Vector3 toPlayer = player.transform.position - hinge.position;
            Vector3 normal = hinge.parent != null ? hinge.parent.TransformDirection(closedRotation * Vector3.forward) : closedRotation * Vector3.forward;
            float side = Vector3.Dot(toPlayer, normal) > 0f ? -1f : 1f;
            targetRotation = closedRotation * Quaternion.AngleAxis(openAngle * side, Vector3.up);
        }
        else
        {
            targetRotation = closedRotation;
        }
        GameAudio.Play(GameAudio.Sfx.Door, hinge.position, 0.7f);
    }

    void Update()
    {
        if (hinge.localRotation != targetRotation)
            hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation, targetRotation, speed * Time.deltaTime);
    }
}
