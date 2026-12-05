using UnityEngine;

/// <summary>Interruptor: enciende y apaga luces y cambia el material de las lámparas.</summary>
public class LightSwitch : MonoBehaviour, IInteractable
{
    public string label = "luces";
    public Light[] lights;
    public Renderer[] lamps;
    public Material onMaterial;
    public Material offMaterial;
    public Transform lever;
    public bool isOn = true;

    void Start() => Apply();

    public string Prompt => $"E: {(isOn ? "apagar" : "encender")} {label}";
    public bool CanInteract(PlayerInteractor player) => true;

    public void Interact(PlayerInteractor player)
    {
        isOn = !isOn;
        Apply();
        GameAudio.Play(GameAudio.Sfx.Click, transform.position, 0.8f);
    }

    void Apply()
    {
        foreach (Light l in lights) if (l != null) l.enabled = isOn;
        foreach (Renderer r in lamps) if (r != null) r.sharedMaterial = isOn ? onMaterial : offMaterial;
        if (lever != null) lever.localRotation = Quaternion.Euler(isOn ? -20f : 20f, 0f, 0f);
    }
}
