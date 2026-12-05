using UnityEngine;

/// <summary>
/// Sonido ambiente en bucle con audio espacial (spatialBlend = 1): la fuente suena más fuerte
/// cuanto más te acercas, y el murmullo del bar solo se oye dentro o cerca del bar.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AmbientSound : MonoBehaviour
{
    public GameAudio.Loop loop = GameAudio.Loop.Water;
    [Range(0f, 1f)] public float volume = 0.6f;
    public float minDistance = 3f;
    public float maxDistance = 30f;
    [Tooltip("false = se oye igual en todas partes (pájaros)")]
    public bool spatial = true;

    void Start()
    {
        AudioSource src = GetComponent<AudioSource>();
        src.clip = GameAudio.Get(loop);
        src.loop = true;
        src.volume = volume;
        src.spatialBlend = spatial ? 1f : 0f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = minDistance;
        src.maxDistance = maxDistance;
        src.dopplerLevel = 0f;
        src.time = Random.Range(0f, src.clip.length * 0.9f);
        src.Play();
    }
}
