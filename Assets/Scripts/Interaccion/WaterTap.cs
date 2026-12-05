using UnityEngine;

/// <summary>Grifo: abre y cierra el chorro (objeto + partículas) y el sonido del agua.</summary>
[RequireComponent(typeof(AudioSource))]
public class WaterTap : MonoBehaviour, IInteractable
{
    public string label = "el grifo";
    public GameObject stream;
    public ParticleSystem splash;
    public Transform handle;

    bool open;
    AudioSource src;
    Vector3 streamScale;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        src.loop = true;
        src.spatialBlend = 1f;
        src.minDistance = 1f;
        src.maxDistance = 9f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.volume = 0.5f;
        src.playOnAwake = false;
        if (stream != null) streamScale = stream.transform.localScale;
        Apply();
    }

    public string Prompt => $"E: {(open ? "cerrar" : "abrir")} {label}";
    public bool CanInteract(PlayerInteractor player) => true;

    public void Interact(PlayerInteractor player)
    {
        open = !open;
        GameAudio.Play(GameAudio.Sfx.Click, transform.position, 0.5f, 1.4f);
        Apply();
    }

    void Apply()
    {
        if (stream != null) stream.SetActive(open);
        if (splash != null) { if (open) splash.Play(); else splash.Stop(); }
        if (handle != null) handle.localRotation = Quaternion.Euler(0f, open ? 70f : 0f, 0f);
        if (open)
        {
            if (src.clip == null) src.clip = GameAudio.Get(GameAudio.Loop.Water);
            src.Play();
        }
        else src.Stop();
    }

    void Update()
    {
        // El chorro "tiembla" un poco para que no parezca un cilindro quieto
        if (open && stream != null)
        {
            float k = 1f + 0.08f * Mathf.Sin(Time.time * 37f);
            stream.transform.localScale = new Vector3(streamScale.x * k, streamScale.y, streamScale.z * k);
        }
    }
}
