using UnityEngine;

/// <summary>Sombrilla que se abre y se cierra con E (la lona se pliega con una animación por código).</summary>
public class ParasolToggle : MonoBehaviour, IInteractable
{
    public Transform canopy;
    public bool isOpen = true;
    public float speed = 3f;

    Vector3 openScale, openPos;
    float k;

    void Awake()
    {
        if (canopy != null) { openScale = canopy.localScale; openPos = canopy.localPosition; }
        k = isOpen ? 1f : 0f;
    }

    public string Prompt => $"E: {(isOpen ? "cerrar" : "abrir")} la sombrilla";
    public bool CanInteract(PlayerInteractor player) => canopy != null;

    public void Interact(PlayerInteractor player)
    {
        isOpen = !isOpen;
        GameAudio.Play(GameAudio.Sfx.Door, transform.position, 0.35f, 1.6f);
    }

    void Update()
    {
        if (canopy == null) return;
        float target = isOpen ? 1f : 0f;
        if (Mathf.Approximately(k, target)) return;
        k = Mathf.MoveTowards(k, target, speed * Time.deltaTime);
        float e = k * k * (3f - 2f * k);   // smoothstep
        // Cerrada: la lona se estrecha y se alarga hacia abajo, como una sombrilla plegada
        canopy.localScale = new Vector3(Mathf.Lerp(0.18f, 1f, e) * openScale.x, Mathf.Lerp(3.5f, 1f, e) * openScale.y, Mathf.Lerp(0.18f, 1f, e) * openScale.z);
        canopy.localPosition = openPos + Vector3.down * Mathf.Lerp(0.35f, 0f, e);
    }
}
