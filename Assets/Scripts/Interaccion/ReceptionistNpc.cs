using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Recepcionista: hereda de NpcDialogue y le añade una misión.
/// La primera vez te explica el recorrido; durante la vuelta te da pistas; al terminar los dos
/// hoyos recoge tu tarjeta y te entrega el trofeo del club (aparece en el mostrador y puedes cogerlo).
/// </summary>
public class ReceptionistNpc : NpcDialogue
{
    [TextArea(2, 6)] public string[] missionLines = { "Juega los dos hoyos y vuelve con la tarjeta." };
    [TextArea(2, 6)] public string[] linesDuringRound = { "¿Qué tal va la vuelta?" };
    public GameObject trophy;

    bool rewarded, briefed;

    protected override void Awake()
    {
        base.Awake();
        if (trophy != null) trophy.SetActive(false);
    }

    bool CanReward => GolfManager.Instance != null && GolfManager.Instance.RoundComplete && !rewarded;

    public override string Prompt => CanReward ? $"E: entregar la tarjeta a {npcName}" : base.Prompt;

    protected override void OpenConversation()
    {
        GolfManager gm = GolfManager.Instance;
        if (CanReward)
        {
            int diff = gm.TotalStrokes - gm.TotalPar;
            string verdict = diff < 0 ? "¡Bajo par! Eso no lo hace cualquiera." : diff == 0 ? "¡Al par! Muy buena vuelta." : "No está nada mal para ser la primera vez.";
            Say(new[]
            {
                $"¿Ya has terminado? Déjame ver la tarjeta... {gm.TotalStrokes} golpes en total, par {gm.TotalPar}.",
                verdict,
                "Toma, el trofeo del Club Valdeencinas es tuyo. Lo tienes aquí, en el mostrador."
            }, () => { GiveTrophy(); ShowMenu("¿Algo más en lo que te pueda ayudar?"); });
            return;
        }
        if (!briefed && missionLines.Length > 0)
        {
            briefed = true;
            Say(missionLines, () => ShowMenu("¿Tienes alguna pregunta?"));
            return;
        }
        base.OpenConversation();
    }

    protected override IEnumerable<DialogueTopic> ExtraTopics()
    {
        GolfManager gm = GolfManager.Instance;
        bool playing = gm != null && !gm.RoundComplete && (gm.CurrentHole >= 0 || gm.TotalPar > 0);
        if (rewarded)
            yield return new DialogueTopic { question = "¿Puedo volver a jugar?", answers = new[] { "¡Claro! Los hoyos siguen abiertos. Y el trofeo te lo quedas, faltaría más." } };
        else if (playing)
            yield return new DialogueTopic { question = "¿Algún consejo para la vuelta?", answers = linesDuringRound };
        else
            yield return new DialogueTopic { question = "¿Me repites qué tengo que hacer?", answers = new[] { string.Join(" ", missionLines) } };
    }

    void GiveTrophy()
    {
        if (rewarded) return;
        rewarded = true;
        if (trophy != null) trophy.SetActive(true);
        if (animator != null) animator.Serve();
        GameAudio.PlayUI(GameAudio.Sfx.Chime, 0.9f);
        HUD.Instance?.Toast("Misión cumplida: ¡Trofeo del club!", 4f, true);
    }
}
