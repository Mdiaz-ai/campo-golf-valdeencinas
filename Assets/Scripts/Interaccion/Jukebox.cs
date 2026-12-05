using UnityEngine;

/// <summary>Gramola del bar: cambia de canción (o la apaga). La música es audio espacial.</summary>
[RequireComponent(typeof(AudioSource))]
public class Jukebox : MonoBehaviour, IInteractable
{
    public Transform speaker;
    public Renderer glow;

    static readonly string[] SongNames = { "«Domingo en el green»", "«Hoyo 19 blues»", "apagada" };
    int song;
    AudioSource src;

    void Start()
    {
        src = GetComponent<AudioSource>();
        src.loop = true;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 2f;
        src.maxDistance = 22f;
        src.volume = 0.45f;
        Apply();
    }

    public string Prompt => $"E: gramola, sonando {SongNames[song]} (cambiar)";
    public bool CanInteract(PlayerInteractor player) => true;

    public void Interact(PlayerInteractor player)
    {
        song = (song + 1) % SongNames.Length;
        GameAudio.Play(GameAudio.Sfx.Click, transform.position, 0.8f);
        Apply();
        HUD.Instance?.Toast($"Gramola: {SongNames[song]}", 2f);
    }

    void Apply()
    {
        if (song == 2) { src.Stop(); return; }
        src.clip = GameAudio.Get(song == 0 ? GameAudio.Loop.MusicA : GameAudio.Loop.MusicB);
        src.Play();
    }

    void Update()
    {
        if (speaker == null) return;
        float beat = src != null && src.isPlaying ? Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * (song == 0 ? 2f : 1.6f))) : 0f;
        speaker.localScale = Vector3.one * (1f + 0.06f * beat);
    }
}
