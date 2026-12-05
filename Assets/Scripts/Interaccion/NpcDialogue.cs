using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Personaje con el que se puede conversar (verbo «conversar»). Conversación sencilla con opciones:
///  1. Saluda (una frase de 'greetings' al azar).
///  2. Muestra un menú (teclas 1-N): los temas de conversación, pedir algo de beber si es camarero,
///     una petición de broma (bailar) y despedirse.
///  3. Cada tema responde con una de sus frases al azar y vuelve al menú ("¿Algo más?").
/// Al pedir una bebida el camarero hace el gesto de servir, la prepara (cafetera, grifo de cerveza...)
/// y la deja en la barra; se apunta en la cuenta (BarTab) y se paga en la caja.
/// Las clases hijas pueden cambiar el saludo o reaccionar al final (virtual / override).
/// </summary>
public class NpcDialogue : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public class DialogueTopic
    {
        public string question;
        [TextArea(2, 5)] public string[] answers;
    }

    [System.Serializable]
    public class DrinkOrder
    {
        public string label;
        public ItemDispenser source;
        public float price = 2f;
        [Tooltip("Lo que dice al servirla")]
        public string line = "Aquí tienes.";
    }

    public string npcName = "Camarero";
    [TextArea(2, 6)] public string[] greetings = { "¡Hola!" };
    public DialogueTopic[] topics = new DialogueTopic[0];
    public DrinkOrder[] drinks = new DrinkOrder[0];
    [Tooltip("Dónde deja las bebidas que sirve")]
    public Transform serveSpot;
    [TextArea(1, 3)] public string[] farewells = { "¡Hasta luego!" };
    [Tooltip("Respuestas a «¿Te sabes algún baile?»")]
    [TextArea(1, 3)] public string[] danceLines = { "¿Aquí? Bueno, venga, pero no se lo digas a nadie." };
    [Tooltip("Sentado: no gira el cuerpo, solo la cabeza")]
    public bool seated;
    public float turnSpeed = 5f;
    public Transform body;
    public NpcAnimator animator;

    // Compatibilidad: frases sueltas (si no hay greetings)
    [HideInInspector] public string[] lines = new string[0];

    Transform listener;
    bool talking;
    Quaternion idleRotation;
    float servingUntil;
    readonly List<System.Action> menuActions = new List<System.Action>();

    protected virtual void Awake()
    {
        if (body == null) body = transform;
        if (animator == null) animator = GetComponentInChildren<NpcAnimator>();
        if (animator != null && animator.displayName == "¿?") animator.displayName = ShortName;
        idleRotation = body.rotation;
    }

    /// <summary>"Paco (Bar Hoyo 19)" → "Paco".</summary>
    public string ShortName => npcName.Split(' ')[0];

    public virtual string Prompt => $"E: hablar con {npcName}";
    public virtual bool CanInteract(PlayerInteractor player) => !talking;

    public void Interact(PlayerInteractor player)
    {
        listener = player.transform;
        talking = true;
        GameAudio.Play(GameAudio.Sfx.Pickup, transform.position, 0.4f, 0.7f);
        if (animator != null && !animator.Busy && Random.value < 0.5f) animator.Wave();
        OpenConversation();
    }

    /// <summary>Primera frase. ReceptionistNpc la sobrescribe para contar la misión.</summary>
    protected virtual void OpenConversation()
    {
        string[] pool = greetings != null && greetings.Length > 0 ? greetings : lines;
        string hello = pool != null && pool.Length > 0 ? pool[Random.Range(0, pool.Length)] : "¡Hola!";
        ShowMenu(hello);
    }

    /// <summary>Muestra una secuencia de frases (E = siguiente) y después el menú.</summary>
    protected void Say(string[] sequence, System.Action then)
    {
        int i = 0;
        void Next()
        {
            bool last = i >= sequence.Length - 1;
            string text = sequence[i++];
            HUD.Instance?.ShowInfo(npcName, text, last ? then : Next, last ? "E: continuar" : "E: siguiente");
        }
        if (sequence == null || sequence.Length == 0) then?.Invoke();
        else Next();
    }

    protected void ShowMenu(string text)
    {
        var options = new List<string>();
        menuActions.Clear();
        foreach (DialogueTopic topic in ExtraTopics())
            AddOption(options, topic.question, () => Answer(topic));
        foreach (DialogueTopic topic in topics)
            AddOption(options, topic.question, () => Answer(topic));
        if (drinks != null && drinks.Length > 0)
            AddOption(options, "¿Me pones algo de beber?", DrinkMenu);
        if (danceLines != null && danceLines.Length > 0 && animator != null && !seated)
            AddOption(options, "¿Te sabes algún baile?", DanceRequest);
        AddOption(options, "Nada, gracias. ¡Hasta luego!", Goodbye);

        // Con 7 teclas de viaje rápido reutilizadas, no más de 7 opciones
        while (options.Count > 7) { options.RemoveAt(options.Count - 2); menuActions.RemoveAt(menuActions.Count - 2); }
        if (animator != null) animator.Talking = true;
        HUD.Instance?.ShowChoices(npcName, text, options.ToArray(), i => menuActions[i]());
    }

    /// <summary>Temas que dependen del estado del juego (las clases hijas los añaden).</summary>
    protected virtual IEnumerable<DialogueTopic> ExtraTopics() { yield break; }

    void AddOption(List<string> options, string text, System.Action action)
    {
        options.Add(text);
        menuActions.Add(action);
    }

    void Answer(DialogueTopic topic)
    {
        string a = topic.answers != null && topic.answers.Length > 0 ? topic.answers[Random.Range(0, topic.answers.Length)] : "Mmm... no sabría decirte.";
        HUD.Instance?.ShowInfo(npcName, a, () => ShowMenu(RandomOf("¿Algo más?", "¿Te puedo ayudar en algo más?", "¿Qué más?")), "E: continuar");
    }

    void DrinkMenu()
    {
        var labels = new List<string>();
        foreach (DrinkOrder d in drinks) labels.Add($"{d.label}  <color=#BBBBBB>({BarTab.Money(d.price)})</color>");
        labels.Add("Mejor nada, gracias");
        HUD.Instance?.ShowChoices(npcName, RandomOf("¿Qué te pongo?", "Tú dirás.", "¿Qué va a ser?"), labels.ToArray(), i =>
        {
            if (i >= drinks.Length) { ShowMenu("Sin problema. ¿Algo más?"); return; }
            Order(drinks[i]);
        });
    }

    void Order(DrinkOrder d)
    {
        if (d.source == null) { ShowMenu("Vaya, se me ha acabado. ¿Otra cosa?"); return; }
        if (d.source is DelayedDispenser dd && dd.Busy) { ShowMenu("Dame un segundo, que la máquina está ocupada. ¿Algo más mientras?"); return; }
        if (animator != null) animator.Serve();
        servingUntil = Time.time + 3f;
        BarTab.Add(d.price);
        Transform at = serveSpot;
        if (d.source is DelayedDispenser delayed)
        {
            delayed.Prepare(at, item => OnServed(d, item));
            HUD.Instance?.ShowInfo(npcName, "¡Marchando! Un momentito...", null, "E: cerrar");
        }
        else
        {
            StartCoroutine(ServeLater(d, at));
            HUD.Instance?.ShowInfo(npcName, "¡Marchando!", null, "E: cerrar");
        }
        if (animator != null) animator.Talking = false;
    }

    IEnumerator ServeLater(DrinkOrder d, Transform at)
    {
        yield return new WaitForSeconds(0.9f);
        GameAudio.Play(GameAudio.Sfx.Pour, transform.position, 0.5f);
        yield return new WaitForSeconds(0.6f);
        Grabbable item = at != null ? d.source.SpawnAt(at.position, at.rotation) : d.source.Spawn();
        OnServed(d, item);
    }

    void OnServed(DrinkOrder d, Grabbable item)
    {
        if (animator != null) animator.Serve();
        HUD.Instance?.Toast($"{ShortName}: «{d.line}» (te lo deja en la barra · cuenta: {BarTab.Money(BarTab.Owed)})", 3.5f);
    }

    void DanceRequest()
    {
        HUD.Instance?.ShowInfo(npcName, danceLines[Random.Range(0, danceLines.Length)], () =>
        {
            animator.Dance();
            if (animator != null) animator.Talking = false;
            talking = false;
            GameAudio.PlayUI(GameAudio.Sfx.Chime, 0.35f);
        }, "E: ¡dale!");
    }

    void Goodbye()
    {
        HUD.Instance?.ShowInfo(npcName, farewells.Length > 0 ? farewells[Random.Range(0, farewells.Length)] : "¡Hasta luego!", Finish, "E: terminar");
    }

    void Finish()
    {
        talking = false;
        if (animator != null) animator.Talking = false;
        OnConversationEnd();
    }

    protected virtual void OnConversationEnd() { }

    protected static string RandomOf(params string[] options) => options[Random.Range(0, options.Length)];

    void Update()
    {
        // Si te alejas o se cierra el panel, se acaba la conversación
        if (talking && listener != null)
        {
            bool far = (listener.position - transform.position).sqrMagnitude > 4.5f * 4.5f;
            if (far && HUD.Instance != null && HUD.Instance.InfoVisible) HUD.Instance.HideInfo();
            if (far || (HUD.Instance != null && !HUD.Instance.InfoVisible))
            {
                talking = false;
                if (animator != null) animator.Talking = false;
            }
        }

        if (seated) return;
        // Mira al jugador mientras habla (o mientras sirve) y vuelve a su postura al terminar.
        Quaternion target = idleRotation;
        if ((talking || Time.time < servingUntil) && listener != null)
        {
            Vector3 dir = Vector3.ProjectOnPlane(listener.position - body.position, Vector3.up);
            if (dir.sqrMagnitude > 0.01f) target = Quaternion.LookRotation(dir);
        }
        if (Time.time < servingUntil && serveSpot != null)
        {
            Vector3 dir = Vector3.ProjectOnPlane(serveSpot.position - body.position, Vector3.up);
            if (dir.sqrMagnitude > 0.01f) target = Quaternion.LookRotation(dir);
        }
        body.rotation = Quaternion.Slerp(body.rotation, target, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));
    }
}
