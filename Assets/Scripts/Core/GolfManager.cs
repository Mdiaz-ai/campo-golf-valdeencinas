using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// Reglas de la partida: qué hoyo se juega, golpes, penalidades, tarjeta y fin de ronda.
/// Es un singleton (GolfManager.Instance) para que la bola, el HUD y los NPCs lo encuentren.
/// </summary>
public class GolfManager : MonoBehaviour
{
    public static GolfManager Instance { get; private set; }

    public HoleDefinition[] holes;
    public GolfBall playerBall;
    [Tooltip("Límites del campo (XZ). Fuera de aquí la bola está fuera de límites.")]
    public Rect bounds = new Rect(-44f, -36f, 88f, 66f);
    public float waterLevel = -0.35f;

    public int CurrentHole { get; private set; } = -1;
    public bool RoundComplete { get; private set; }
    public event System.Action RoundCompleted;

    int[] strokes;
    bool[] done;
    readonly List<HoleCup> practiceCups = new List<HoleCup>();

    // Nombre de cada resultado respecto al par (Dictionary con claves negativas y positivas).
    static readonly Dictionary<int, string> ScoreNames = new Dictionary<int, string>
    {
        { -3, "¡Albatros!" }, { -2, "¡Eagle!" }, { -1, "¡Birdie!" }, { 0, "Par" },
        { 1, "Bogey" }, { 2, "Doble bogey" }, { 3, "Triple bogey" }
    };

    void Awake()
    {
        Instance = this;
        strokes = new int[holes.Length];
        done = new bool[holes.Length];
        GolfBall.WaterLevel = waterLevel;
        foreach (HoleCup cup in FindObjectsByType<HoleCup>(FindObjectsSortMode.None))
            if (cup.isPractice) practiceCups.Add(cup);

        // Las bolas no chocan con los muros invisibles que solo frenan al jugador.
        Physics.IgnoreLayerCollision(Layers.PlayerBlocker, Layers.Ball, true);
        Physics.IgnoreLayerCollision(Layers.Player, Layers.Ball, true);
    }

    void Start()
    {
        if (playerBall != null) playerBall.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!FirstPersonController.IsCursorLocked) return;
        if (GameInput.GoToBall.WasPressedThisFrame()) GoToBall();
    }

    // ---------- Consultas ----------

    public bool InBounds(Vector3 p) => bounds.Contains(new Vector2(p.x, p.z));
    public bool IsHoleDone(int i) => done[i];
    public int Strokes(int i) => strokes[i];
    public HoleDefinition Current => CurrentHole >= 0 ? holes[CurrentHole] : null;
    public bool CanPlay(GolfBall ball) => ball == playerBall && CurrentHole >= 0 && !done[CurrentHole];

    public HoleCup TargetCupFor(GolfBall ball)
    {
        if (ball.isPractice)
        {
            HoleCup best = null;
            float bestD = float.MaxValue;
            foreach (HoleCup c in practiceCups)
            {
                float d = (c.transform.position - ball.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            return best;
        }
        return Current != null ? Current.cup : null;
    }

    public int TotalStrokes { get { int s = 0; for (int i = 0; i < holes.Length; i++) if (done[i]) s += strokes[i]; return s; } }
    public int TotalPar { get { int s = 0; for (int i = 0; i < holes.Length; i++) if (done[i]) s += holes[i].par; return s; } }

    public static string ScoreName(int strokes, int par)
    {
        if (strokes == 1) return "¡¡HOYO EN UNO!!";
        int diff = strokes - par;
        return ScoreNames.TryGetValue(diff, out string name) ? name : $"+{diff}";
    }

    // ---------- Partida ----------

    public void StartHole(int index)
    {
        HoleDefinition hole = holes[index];
        CurrentHole = index;
        strokes[index] = 0;
        done[index] = false;

        playerBall.gameObject.SetActive(true);
        playerBall.PlaceAt(hole.tee.position + Vector3.up * (GolfBall.Radius + 0.06f), true);

        HUD.Instance?.Toast($"Hoyo {hole.number} · «{hole.holeName}» · Par {hole.par} · {hole.Length:0} m", 3.5f, true);
        GameAudio.PlayUI(GameAudio.Sfx.Chime, 0.4f);
    }

    public void OnStroke(GolfBall ball)
    {
        if (ball != playerBall || CurrentHole < 0) return;
        strokes[CurrentHole]++;
    }

    public void Penalty(string reason)
    {
        if (CurrentHole < 0 || done[CurrentHole]) return;
        strokes[CurrentHole]++;
        HUD.Instance?.Toast($"{reason}: +1 golpe de penalidad", 3f);
        GameAudio.PlayUI(GameAudio.Sfx.Penalty, 0.6f);
    }

    public void OnBallStopped(GolfBall ball)
    {
        if (ball != playerBall || CurrentHole < 0 || done[CurrentHole]) return;
        HoleCup cup = Current.cup;
        float d = Vector3.Distance(ball.transform.position, cup.transform.position);
        if (strokes[CurrentHole] > 0)
            HUD.Instance?.Toast($"Bola en {(ball.OnTee ? "salida" : SurfaceZone.DisplayName(ball.Surface))} · a {d:0.0} m · B para ir a la bola", 2.5f);
    }

    public void OnBallLost(GolfBall ball, string reason)
    {
        if (ball != playerBall) return;
        Penalty(reason);
        // Golpe y distancia: se repite desde donde se jugó el último golpe.
        bool fromTee = Current != null && Vector3.Distance(ball.LastStrokePosition, Current.tee.position) < 1.5f;
        ball.PlaceAt(ball.LastStrokePosition + Vector3.up * 0.15f, fromTee);
    }

    public void OnHoled(GolfBall ball, HoleCup cup)
    {
        if (ball.isPractice)
        {
            HUD.Instance?.Toast("¡Dentro! (prácticas)", 1.5f);
            return;
        }
        if (CurrentHole < 0) return;

        int i = CurrentHole;
        done[i] = true;
        HoleDefinition hole = holes[i];
        string score = ScoreName(strokes[i], hole.par);
        HUD.Instance?.Toast($"{score}\nHoyo {hole.number} en {strokes[i]} golpes (par {hole.par})", 4.5f, true);
        GameAudio.PlayUI(GameAudio.Sfx.Chime, 0.8f);
        FirstPersonController.Instance?.AddShake(0.2f);

        ball.gameObject.SetActive(false);
        CurrentHole = -1;

        bool all = true;
        foreach (bool d in done) all &= d;
        if (all && !RoundComplete)
        {
            RoundComplete = true;
            RoundCompleted?.Invoke();
            HUD.Instance?.Toast($"¡Ronda terminada! {TotalStrokes} golpes (par {TotalPar}).\nMisión: entrega tu tarjeta en Recepción.", 6f, true);
        }
        else if (i + 1 < holes.Length && !done[i + 1])
        {
            HUD.Instance?.Toast($"Siguiente: Hoyo {holes[i + 1].number}. Sigue el camino (o pulsa H para ver los atajos).", 4f);
        }
    }

    /// <summary>Tecla B: te coloca detrás de tu bola mirando a la bandera.</summary>
    public void GoToBall()
    {
        if (playerBall == null || !playerBall.gameObject.activeInHierarchy || playerBall.IsHeld) return;
        FirstPersonController fpc = FirstPersonController.Instance;
        if (fpc == null) return;

        Vector3 ballPos = playerBall.transform.position;
        Vector3 target = Current != null ? Current.cup.transform.position : ballPos + Vector3.forward;
        Vector3 dir = Vector3.ProjectOnPlane(target - ballPos, Vector3.up).normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;

        Vector3 feet = ballPos - dir * 1.3f;
        if (Physics.Raycast(feet + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 20f, ~(Layers.BallMask | (1 << Layers.Player) | Layers.PlayerBlockerMask), QueryTriggerInteraction.Ignore))
            feet = hit.point;
        float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
        fpc.TeleportTo(feet, yaw, 35f);
    }

    public string BuildScorecard()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < holes.Length; i++)
        {
            HoleDefinition h = holes[i];
            string result = done[i] ? $"{strokes[i]}  ({ScoreName(strokes[i], h.par)})"
                          : CurrentHole == i ? $"{strokes[i]}  (jugando)" : "-";
            sb.AppendLine($"Hoyo {h.number}  «{h.holeName}»   Par {h.par}   {h.Length:0} m   ·   {result}");
        }
        sb.AppendLine();
        sb.Append(TotalPar > 0 ? $"Total: {TotalStrokes} golpes  (par {TotalPar}, {(TotalStrokes - TotalPar >= 0 ? "+" : "")}{TotalStrokes - TotalPar})" : "Total: aún no has terminado ningún hoyo");
        return sb.ToString();
    }
}
