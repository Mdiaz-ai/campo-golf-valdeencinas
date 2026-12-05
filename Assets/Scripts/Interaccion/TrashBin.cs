using UnityEngine;

/// <summary>
/// Papelera. Dos formas de usarla:
///  - Mirándola con algo en la mano, E: lo tiras dentro.
///  - Lanzándole el objeto (clic): si entra por la boca (trigger), "¡Canasta!".
/// Lo que viene de un dispensador vuelve a su pool (se recicla de verdad, no se destruye).
/// </summary>
public class TrashBin : MonoBehaviour, IItemReceiver, IInteractable
{
    public string label = "la papelera";
    int baskets;

    // Solo lo que sale de un dispensador (latas, cafés, bolas de prácticas): los palos, la toalla
    // o el trofeo son del club y no se tiran.
    public bool CanReceive(Grabbable item) => item != null && item.owner != null;
    public string ReceivePrompt(Grabbable item) => $"E: tirar {item.displayName} a {label}";

    public void Receive(Grabbable item, PlayerInteractor player)
    {
        player.Release(false);
        Swallow(item, false);
    }

    // Mirarla sin nada en la mano
    public string Prompt => "Papelera (lánzale la lata vacía con clic)";
    public bool CanInteract(PlayerInteractor player) => player.Held == null;
    public void Interact(PlayerInteractor player)
    {
        GameAudio.Play(GameAudio.Sfx.Trash, transform.position, 0.3f, 1.4f);
        HUD.Instance?.Toast(baskets > 0 ? $"Llevas {baskets} canasta{(baskets == 1 ? "" : "s")}." : "Vacía. Prueba a encestar algo desde lejos.", 2f);
    }

    void OnTriggerEnter(Collider other)
    {
        Grabbable item = other.GetComponentInParent<Grabbable>();
        if (item == null || item.IsHeld || !CanReceive(item)) return;
        Rigidbody rb = item.GetComponent<Rigidbody>();
        if (rb == null || rb.linearVelocity.y > 0.5f) return;   // solo si cae dentro
        bool fromFar = FirstPersonController.Instance != null &&
                       Vector3.Distance(FirstPersonController.Instance.transform.position, transform.position) > 2.2f;
        Swallow(item, fromFar);
    }

    void Swallow(Grabbable item, bool basket)
    {
        GameAudio.Play(GameAudio.Sfx.Trash, transform.position, 0.8f);
        if (basket)
        {
            baskets++;
            GameAudio.PlayUI(GameAudio.Sfx.Chime, 0.5f);
            HUD.Instance?.Toast("¡Canasta!", 1.8f, true);
        }
        else HUD.Instance?.Toast($"{Capitalize(item.displayName)} a la papelera. ¡Gracias por cuidar el club!", 2f);

        if (item.owner != null) item.owner.Recycle(item);
        else item.gameObject.SetActive(false);
    }

    static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
}
