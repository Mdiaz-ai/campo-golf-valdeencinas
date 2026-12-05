using UnityEngine;

/// <summary>
/// Timbre de mostrador. Suena y, si hay un personaje asignado, este se gira y te saluda
/// (gesto con el brazo). Tocarlo muchas veces seguidas tiene premio... de paciencia.
/// </summary>
public class ServiceBell : MonoBehaviour, IInteractable
{
    public Transform button;
    public NpcAnimator attendant;
    public string attendantName = "Lucía";

    float lastRing = -10f;
    int spam;

    public string Prompt => "E: tocar el timbre";
    public bool CanInteract(PlayerInteractor player) => true;

    public void Interact(PlayerInteractor player)
    {
        spam = Time.time - lastRing < 1.2f ? spam + 1 : 0;
        lastRing = Time.time;
        GameAudio.Play(GameAudio.Sfx.Bell, transform.position, 0.8f);
        if (button != null) button.localPosition = new Vector3(0f, button.localPosition.y - 0.006f, 0f);
        if (attendant != null)
        {
            attendant.Wave();
            attendant.LookAtPlayerFor(3f);
        }
        if (spam == 4) HUD.Instance?.Toast($"{attendantName}: «¡Ya voy, ya voy! Que te he oído a la primera...»", 3f);
        else if (spam == 0) HUD.Instance?.Toast($"{attendantName}: «¡Enseguida te atiendo!»", 2f);
    }

    void Update()
    {
        if (button == null) return;
        Vector3 p = button.localPosition;
        button.localPosition = new Vector3(p.x, Mathf.MoveTowards(p.y, restY, Time.deltaTime * 0.05f), p.z);
    }

    float restY;
    void Awake() { if (button != null) restY = button.localPosition.y; }
}
