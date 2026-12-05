using UnityEngine;

/// <summary>Cartel o ficha informativa: al pulsar E muestra un panel con texto.</summary>
public class InfoPoint : MonoBehaviour, IInteractable
{
    public string title = "Información";
    [TextArea(3, 10)] public string body = "";
    public string verb = "leer";

    public string Prompt => $"E: {verb} «{title}»";
    public bool CanInteract(PlayerInteractor player) => true;

    public void Interact(PlayerInteractor player)
    {
        GameAudio.Play(GameAudio.Sfx.Click, transform.position, 0.5f);
        HUD.Instance?.ShowInfo(title, body);
    }
}
