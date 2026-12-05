using System.Collections;
using UnityEngine;

/// <summary>
/// Dispensador que tarda un poco en preparar lo que da: la cafetera muele y echa el café,
/// el grifo de cerveza tira la caña. Mientras tanto suena, sale vapor o el chorro, y no
/// se puede volver a usar. Hereda el pool de objetos de ItemDispenser.
/// </summary>
public class DelayedDispenser : ItemDispenser
{
    public float prepareTime = 2.2f;
    public GameAudio.Sfx sound = GameAudio.Sfx.Grind;
    [Tooltip("Vapor, espuma... (opcional)")]
    public ParticleSystem effect;
    [Tooltip("Chorro de líquido que se ve mientras se prepara (opcional)")]
    public GameObject stream;
    public string readyMessage = "¡Listo!";

    bool busy;
    public bool Busy => busy;

    protected override void Awake()
    {
        base.Awake();
        if (stream != null) stream.SetActive(false);
    }

    public override string Prompt => busy ? "Preparando..." : $"E: {actionText}";
    public override bool CanInteract(PlayerInteractor player) => !busy && base.CanInteract(player);
    public override void Interact(PlayerInteractor player) => Prepare(null);

    /// <summary>Prepara uno. Si 'at' tiene valor, lo deja ahí (lo usa el camarero para servir en la barra).</summary>
    public void Prepare(Transform at, System.Action<Grabbable> onReady = null)
    {
        if (!busy) StartCoroutine(PrepareRoutine(at, onReady));
    }

    IEnumerator PrepareRoutine(Transform at, System.Action<Grabbable> onReady)
    {
        busy = true;
        GameAudio.Play(sound, transform.position, 0.8f);
        if (effect != null) effect.Play();
        if (stream != null) stream.SetActive(true);
        yield return new WaitForSeconds(prepareTime);
        if (stream != null) stream.SetActive(false);
        if (effect != null) effect.Stop();

        Grabbable item = at != null ? SpawnAt(at.position, at.rotation) : Spawn();
        GameAudio.Play(GameAudio.Sfx.Click, transform.position, 0.6f);
        if (at == null && !string.IsNullOrEmpty(readyMessage)) HUD.Instance?.Toast(readyMessage, 2f);
        busy = false;
        onReady?.Invoke(item);
    }
}
