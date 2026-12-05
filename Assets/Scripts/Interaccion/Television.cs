using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tele del bar. Con E se enciende y va cambiando de canal; el último canal la apaga.
/// Cada canal es una imagen (capturas del propio campo) con un rótulo, un parpadeo suave del
/// brillo de la pantalla y el sonido de la retransmisión (audio espacial).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class Television : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public class Channel
    {
        public string name;
        public Texture2D image;
        public string caption;
    }

    public Channel[] channels;
    public Renderer screen;
    public Light glow;
    public Text captionText;
    public Material offMaterial;
    [Tooltip("Material Unlit/Texture creado en el editor (así el shader entra en la build)")]
    public Material screenMaterial;

    int current = -1;   // -1 = apagada
    AudioSource src;
    Material onMaterial;
    float zapUntil;

    void Awake()
    {
        src = GetComponent<AudioSource>();
        src.loop = true;
        src.spatialBlend = 1f;
        src.minDistance = 1.5f;
        src.maxDistance = 14f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.volume = 0.35f;
        src.playOnAwake = false;
        if (screen != null && screenMaterial != null)
            onMaterial = new Material(screenMaterial) { name = "PantallaTV (runtime)" };
        Apply();
    }

    public string Prompt => current < 0 ? "E: encender la tele" :
        current == channels.Length - 1 ? $"E: apagar la tele  ({channels[current].name})" : $"E: cambiar de canal  ({channels[current].name})";

    public bool CanInteract(PlayerInteractor player) => channels != null && channels.Length > 0;

    public void Interact(PlayerInteractor player)
    {
        current = current + 1 >= channels.Length ? -1 : current + 1;
        GameAudio.Play(current < 0 ? GameAudio.Sfx.Click : GameAudio.Sfx.TvOn, transform.position, 0.6f);
        zapUntil = Time.time + 0.18f;
        Apply();
        if (current >= 0) HUD.Instance?.Toast($"Tele: {channels[current].name}", 1.6f);
    }

    void Apply()
    {
        bool on = current >= 0;
        if (screen != null)
        {
            if (on && onMaterial != null && channels[current].image != null)
            {
                onMaterial.mainTexture = channels[current].image;
                screen.sharedMaterial = onMaterial;
            }
            else screen.sharedMaterial = offMaterial;
        }
        if (glow != null) glow.enabled = on;
        if (captionText != null)
        {
            captionText.gameObject.SetActive(on);
            if (on) captionText.text = channels[current].caption;
        }
        if (on)
        {
            if (src.clip == null) src.clip = GameAudio.Get(GameAudio.Loop.TvCrowd);
            if (!src.isPlaying) src.Play();
        }
        else src.Stop();
    }

    void Update()
    {
        if (current < 0) return;
        float t = Time.time;
        // "Nieve" corta al cambiar de canal y luego un parpadeo suave, como la luz de una tele real
        bool zap = t < zapUntil;
        if (onMaterial != null) onMaterial.color = zap ? new Color(0.4f, 0.4f, 0.4f) : Color.white * (0.92f + 0.08f * Mathf.PerlinNoise(t * 3f, 0f));
        if (glow != null) glow.intensity = (zap ? 0.2f : 0.55f) + 0.25f * Mathf.PerlinNoise(t * 2.2f, 1.3f);
    }
}
