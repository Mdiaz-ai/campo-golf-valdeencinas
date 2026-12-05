using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum ReticleState { Idle, Interact, Ball, Holding }

/// <summary>
/// Interfaz construida por código con uGUI. Responde a las dos preguntas del enunciado:
///  - ¿Dónde estoy?  → nombre de la zona y superficie (arriba a la izquierda) y minimapa con tu posición.
///  - ¿Qué puedo hacer? → retícula que cambia, resaltado del objeto, texto de la acción disponible,
///    barra de potencia, estado del hoyo, ayuda (H) y tarjeta (Tab).
/// </summary>
public class HUD : MonoBehaviour
{
    public static HUD Instance { get; private set; }

    [Header("Minimapa")]
    public Camera mapCamera;
    public string clubName = "Club de Golf Valdeencinas";

    Font font;
    Sprite circle, ring, triangle;
    RectTransform canvasRect;

    Image reticle;
    Text prompt, areaTitle, areaSub, holeInfo, toast, infoTitle, infoBody, infoHint, scorecardText, helpText, powerLabel, pauseSens, pauseShake;
    GameObject infoPanel, scorecardPanel, helpPanel, pausePanel, powerPanel;
    RectTransform powerFill;
    CanvasGroup toastGroup;
    float toastUntil;

    RawImage mapImage;
    RectTransform mapRect, playerArrow, ballDot;
    readonly List<(RectTransform dot, Transform target)> mapMarkers = new List<(RectTransform, Transform)>();
    RenderTexture mapTexture;
    bool bigMap;
    float nextAreaCheck;

    System.Action onInfoAdvance;
    System.Action<int> onChoice;
    int choiceCount;
    RectTransform infoRect, infoBodyRect;

    /// <summary>Frame en el que se eligió una opción (para que esa tecla 1-4 no active también el viaje rápido).</summary>
    public int LastChoiceFrame { get; private set; } = -1;
    public bool ChoicesVisible => InfoVisible && onChoice != null;

    public bool InfoVisible => infoPanel != null && infoPanel.activeSelf;
    public bool PointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    // ======================================================================
    void Awake()
    {
        Instance = this;
        GameInput.Init();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        circle = MakeSprite(64, (x, y) => Mathf.Clamp01(32f - Mathf.Sqrt(x * x + y * y)));
        ring = MakeSprite(64, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return Mathf.Clamp01(1.5f - Mathf.Abs(r - 26f)); });
        triangle = MakeSprite(64, (x, y) => (y < 28f && y > -24f && Mathf.Abs(x) < (28f - y) * 0.45f) ? 1f : 0f);
        Build();
    }

    void Start()
    {
        ShowHelp(true);
        Invoke(nameof(HideHelpIfIntro), 14f);
        Invoke(nameof(RenderMap), 0.3f);
        Toast($"Bienvenido al {clubName}", 4f, true);
    }

    void HideHelpIfIntro() => ShowHelp(false);

    // ======================================================================
    //  API pública
    // ======================================================================
    public void SetPrompt(string text)
    {
        if (prompt.text != text) prompt.text = text;
    }

    public void SetReticle(ReticleState state)
    {
        switch (state)
        {
            case ReticleState.Interact: SetReticle(ring, 34f, new Color(0.45f, 1f, 0.55f)); break;
            case ReticleState.Ball: SetReticle(ring, 40f, new Color(1f, 0.9f, 0.3f)); break;
            case ReticleState.Holding: SetReticle(ring, 26f, new Color(0.5f, 0.85f, 1f)); break;
            default: SetReticle(circle, 7f, new Color(1f, 1f, 1f, 0.75f)); break;
        }
    }

    void SetReticle(Sprite s, float size, Color c)
    {
        reticle.sprite = s;
        reticle.rectTransform.sizeDelta = Vector2.one * size;
        reticle.color = c;
    }

    /// <summary>power &lt; 0 oculta la barra.</summary>
    public void SetPower(float power, string club)
    {
        bool show = power >= 0f;
        if (powerPanel.activeSelf != show) powerPanel.SetActive(show);
        if (!show) return;
        powerFill.anchorMax = new Vector2(power, 1f);
        powerFill.GetComponent<Image>().color = Color.Lerp(new Color(0.3f, 0.85f, 0.3f), new Color(0.95f, 0.3f, 0.2f), power);
        powerLabel.text = $"{club}   {power * 100f:0}%";
    }

    public void Toast(string text, float seconds = 2.5f, bool big = false)
    {
        toast.text = text;
        toast.fontSize = big ? 40 : 28;
        toastUntil = Time.unscaledTime + seconds;
        toastGroup.alpha = 1f;
    }

    public void ShowInfo(string title, string body, System.Action onAdvance = null, string hint = "E: cerrar")
    {
        infoTitle.text = title;
        infoBody.text = body;
        infoHint.text = hint;
        onInfoAdvance = onAdvance;
        onChoice = null;
        SetInfoSize(290f);
        infoPanel.SetActive(true);
    }

    /// <summary>Diálogo con opciones: se elige con las teclas 1, 2, 3...</summary>
    public void ShowChoices(string title, string body, string[] options, System.Action<int> onChoose)
    {
        var sb = new System.Text.StringBuilder(body);
        sb.Append("\n");
        for (int i = 0; i < options.Length; i++)
            sb.Append($"\n<color=#FFE08A><b>{i + 1}</b></color>   {options[i]}");
        infoTitle.text = title;
        infoBody.text = sb.ToString();
        infoHint.text = $"Pulsa 1-{options.Length} para responder";
        onInfoAdvance = null;
        onChoice = onChoose;
        choiceCount = options.Length;
        SetInfoSize(310f + 30f * options.Length);
        infoPanel.SetActive(true);
    }

    void SetInfoSize(float height)
    {
        if (infoRect == null) return;
        infoRect.sizeDelta = new Vector2(infoRect.sizeDelta.x, height);
        infoBodyRect.sizeDelta = new Vector2(infoBodyRect.sizeDelta.x, height - 110f);
    }

    public void HideInfo()
    {
        infoPanel.SetActive(false);
        onInfoAdvance = null;
        onChoice = null;
    }

    /// <summary>E con un panel abierto: pasa a la siguiente frase o lo cierra.</summary>
    public void AdvanceInfo()
    {
        if (onChoice != null) return;   // con opciones se responde con los números
        System.Action next = onInfoAdvance;
        HideInfo();
        GameAudio.PlayUI(GameAudio.Sfx.Click, 0.3f);
        next?.Invoke();
    }

    public void AddMapMarker(Transform target, Color color, float size = 10f)
    {
        RectTransform dot = NewImage("Marcador", mapRect, circle, color).rectTransform;
        dot.sizeDelta = Vector2.one * size;
        mapMarkers.Add((dot, target));
        playerArrow.SetAsLastSibling();
    }

    // ======================================================================
    void Update()
    {
        bool locked = FirstPersonController.IsCursorLocked;

        // Pausa (cuando el ratón está libre)
        if (pausePanel.activeSelf == locked)
        {
            pausePanel.SetActive(!locked);
            RefreshPauseTexts();
        }

        if (locked && ChoicesVisible)
        {
            for (int i = 0; i < choiceCount && i < GameInput.Travel.Length; i++)
            {
                if (!GameInput.Travel[i].WasPressedThisFrame()) continue;
                System.Action<int> choose = onChoice;
                LastChoiceFrame = Time.frameCount;
                HideInfo();
                GameAudio.PlayUI(GameAudio.Sfx.Click, 0.3f);
                choose(i);
                break;
            }
        }

        if (locked)
        {
            if (GameInput.Help.WasPressedThisFrame()) ShowHelp(!helpPanel.activeSelf);
            if (GameInput.Map.WasPressedThisFrame()) SetBigMap(!bigMap);
        }
        scorecardPanel.SetActive(locked && GameInput.Scorecard.IsPressed());
        if (scorecardPanel.activeSelf && GolfManager.Instance != null) scorecardText.text = GolfManager.Instance.BuildScorecard();

        // Toast que se desvanece
        float remaining = toastUntil - Time.unscaledTime;
        toastGroup.alpha = Mathf.Clamp01(remaining / 0.5f);

        if (Time.unscaledTime >= nextAreaCheck)
        {
            nextAreaCheck = Time.unscaledTime + 0.2f;
            UpdateWhereAmI();
            UpdateHoleInfo();
        }
        UpdateMapMarkers();
    }

    void UpdateWhereAmI()
    {
        FirstPersonController fpc = FirstPersonController.Instance;
        if (fpc == null) return;
        Vector3 p = fpc.transform.position;
        NamedArea area = NamedArea.Find(p);
        string title = area != null ? area.areaName : "Campo";
        string sub = area != null && !string.IsNullOrEmpty(area.group) ? area.group : clubName;
        if (area == null || area.outdoor)
            sub += $"  ·  pisas: {SurfaceZone.DisplayName(SurfaceZone.Sample(p))}";
        areaTitle.text = title;
        areaSub.text = sub;
    }

    void UpdateHoleInfo()
    {
        GolfManager gm = GolfManager.Instance;
        if (gm == null) { holeInfo.text = ""; return; }
        HoleDefinition h = gm.Current;
        if (h == null)
        {
            holeInfo.text = gm.RoundComplete
                ? $"Ronda terminada: {gm.TotalStrokes} golpes (par {gm.TotalPar})\nMisión: entrega la tarjeta en Recepción"
                : "Sin hoyo en juego\nVe a una salida y pulsa E (teclas 4 y 6)";
            return;
        }
        GolfBall ball = gm.playerBall;
        string ballInfo = "";
        if (ball != null && ball.gameObject.activeInHierarchy)
        {
            float d = Vector3.Distance(ball.transform.position, h.cup.transform.position);
            ballInfo = $"\nBola: {(ball.OnTee ? "salida" : SurfaceZone.DisplayName(ball.Surface))} · {d:0.0} m a bandera";
        }
        holeInfo.text = $"HOYO {h.number} · PAR {h.par} · Golpes: {gm.Strokes(gm.CurrentHole)}{ballInfo}";
    }

    // ======================================================================
    //  Minimapa
    // ======================================================================
    void RenderMap()
    {
        if (mapCamera == null) { mapRect.gameObject.SetActive(false); return; }
        mapTexture = new RenderTexture(768, 576, 16);
        mapCamera.targetTexture = mapTexture;
        bool fog = RenderSettings.fog;
        RenderSettings.fog = false;   // la niebla "lava" la vista cenital
        mapCamera.Render();
        RenderSettings.fog = fog;
        mapCamera.enabled = false;
        mapImage.texture = mapTexture;
    }

    Vector2 WorldToMap(Vector3 world)
    {
        Vector3 c = mapCamera.transform.position;
        float halfH = mapCamera.orthographicSize, halfW = halfH * mapCamera.aspect;
        float u = (world.x - c.x) / (2f * halfW);
        float v = (world.z - c.z) / (2f * halfH);
        Vector2 size = mapRect.rect.size;
        return new Vector2(u * size.x, v * size.y);
    }

    void UpdateMapMarkers()
    {
        if (mapCamera == null) return;
        FirstPersonController fpc = FirstPersonController.Instance;
        if (fpc != null)
        {
            playerArrow.anchoredPosition = WorldToMap(fpc.transform.position);
            playerArrow.localRotation = Quaternion.Euler(0f, 0f, -fpc.Yaw);
        }
        GolfManager gm = GolfManager.Instance;
        bool showBall = gm != null && gm.playerBall != null && gm.playerBall.gameObject.activeInHierarchy;
        ballDot.gameObject.SetActive(showBall);
        if (showBall) ballDot.anchoredPosition = WorldToMap(gm.playerBall.transform.position);
        foreach (var (dot, target) in mapMarkers)
            if (target != null) dot.anchoredPosition = WorldToMap(target.position);
    }

    void SetBigMap(bool big)
    {
        bigMap = big;
        if (big)
        {
            mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = new Vector2(0.5f, 0.5f);
            mapRect.anchoredPosition = Vector2.zero;
            mapRect.sizeDelta = new Vector2(960f, 720f);
        }
        else
        {
            mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = new Vector2(1f, 1f);
            mapRect.anchoredPosition = new Vector2(-24f, -24f);
            mapRect.sizeDelta = new Vector2(320f, 240f);
        }
    }

    // ======================================================================
    //  Paneles
    // ======================================================================
    void ShowHelp(bool show)
    {
        CancelInvoke(nameof(HideHelpIfIntro));
        helpPanel.SetActive(show);
        if (!show) return;
        QuickTravel qt = FindFirstObjectByType<QuickTravel>();
        helpText.text =
            "<b>Moverse</b>  WASD / flechas · Mayús: correr · Espacio: saltar · Ratón: mirar\n" +
            "<b>Usar</b>  E: abrir puertas, hablar, coger/soltar, sentarte, subir al carrito, leer, empezar hoyo\n" +
            "<b>Hablar</b>  elige la respuesta con 1-N · pide bebidas a los camareros y paga en la caja\n" +
            "<b>Golpear</b>  mira la bola, MANTÉN el clic y suéltalo con la potencia que quieras\n" +
            "      (el palo cambia solo: hierro en la salida, wedge en calle/rough, sand wedge en bunker, putter en green)\n" +
            "<b>Objetos</b>  clic: lanzar · F / clic dcho: beber · E mirando la papelera: tirarlo\n" +
            "<b>Sentado</b>  Espacio: levantarte · en el carrito, WASD para conducir\n" +
            "<b>Interfaz</b>  Tab: tarjeta · M: mapa grande · B: ir a tu bola · H: esta ayuda · Esc: pausa\n" +
            (qt != null ? "<b>Viaje rápido</b>  " + qt.Describe() : "");
    }

    void RefreshPauseTexts()
    {
        pauseSens.text = $"Sensibilidad del ratón: {GameSettings.Sensitivity / GameSettings.DefaultSensitivity * 100f:0}%";
        pauseShake.text = $"Temblor de cámara y retroceso: {(GameSettings.ScreenShake ? "SÍ" : "NO")}";
    }

    // ======================================================================
    //  Construcción de la interfaz
    // ======================================================================
    void Build()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRect = (RectTransform)canvasGo.transform;

        // --- Retícula ---
        reticle = NewImage("Reticula", canvasRect, circle, Color.white);
        Place(reticle.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 7f);
        SetReticle(ReticleState.Idle);

        // --- Acción disponible ---
        prompt = NewText("Accion", canvasRect, 30, TextAnchor.MiddleCenter);
        Place(prompt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 60f));

        // --- ¿Dónde estoy? ---
        RectTransform where = NewPanel("DondeEstoy", canvasRect, new Color(0f, 0f, 0f, 0.45f));
        Place(where, new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(560f, 96f), new Vector2(0f, 1f));
        Text whereLabel = NewText("Etiqueta", where, 16, TextAnchor.UpperLeft);
        whereLabel.text = "ESTÁS EN";
        whereLabel.color = new Color(1f, 1f, 1f, 0.6f);
        Place(whereLabel.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(520f, 22f), new Vector2(0f, 1f));
        areaTitle = NewText("Zona", where, 34, TextAnchor.UpperLeft);
        areaTitle.fontStyle = FontStyle.Bold;
        Place(areaTitle.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -26f), new Vector2(530f, 40f), new Vector2(0f, 1f));
        areaSub = NewText("Sub", where, 18, TextAnchor.UpperLeft);
        areaSub.color = new Color(0.85f, 0.95f, 0.85f);
        Place(areaSub.rectTransform, new Vector2(0f, 1f), new Vector2(16f, -66f), new Vector2(530f, 24f), new Vector2(0f, 1f));

        // --- Minimapa ---
        var mapGo = new GameObject("Minimapa", typeof(RectTransform), typeof(RawImage), typeof(Outline));
        mapGo.transform.SetParent(canvasRect, false);
        mapImage = mapGo.GetComponent<RawImage>();
        mapImage.color = new Color(1f, 1f, 1f, 0.92f);
        mapGo.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        mapGo.GetComponent<Outline>().effectDistance = new Vector2(3f, -3f);
        mapRect = (RectTransform)mapGo.transform;
        SetBigMap(false);
        Text north = NewText("Norte", mapRect, 22, TextAnchor.UpperCenter);
        north.text = "N";
        north.fontStyle = FontStyle.Bold;
        Place(north.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(80f, 28f), new Vector2(0.5f, 1f));
        ballDot = NewImage("Bola", mapRect, circle, new Color(1f, 0.95f, 0.2f)).rectTransform;
        ballDot.sizeDelta = Vector2.one * 12f;
        playerArrow = NewImage("Jugador", mapRect, triangle, new Color(1f, 0.25f, 0.2f)).rectTransform;
        playerArrow.sizeDelta = Vector2.one * 22f;

        // --- Estado del hoyo (debajo del minimapa) ---
        RectTransform holePanel = NewPanel("Hoyo", canvasRect, new Color(0f, 0f, 0f, 0.45f));
        Place(holePanel, new Vector2(1f, 1f), new Vector2(-24f, -276f), new Vector2(520f, 70f), new Vector2(1f, 1f));
        holeInfo = NewText("Texto", holePanel, 20, TextAnchor.MiddleRight);
        Stretch(holeInfo.rectTransform, 12f);

        // --- Barra de potencia ---
        powerPanel = NewPanel("Potencia", canvasRect, new Color(0f, 0f, 0f, 0.6f)).gameObject;
        RectTransform pr = (RectTransform)powerPanel.transform;
        Place(pr, new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(520f, 34f));
        powerFill = NewPanel("Relleno", pr, Color.green);
        powerFill.anchorMin = Vector2.zero;
        powerFill.anchorMax = new Vector2(0.5f, 1f);
        powerFill.offsetMin = new Vector2(3f, 3f);
        powerFill.offsetMax = new Vector2(-3f, -3f);
        powerLabel = NewText("Texto", pr, 20, TextAnchor.MiddleCenter);
        powerLabel.fontStyle = FontStyle.Bold;
        Stretch(powerLabel.rectTransform, 0f);
        powerPanel.SetActive(false);

        // --- Toast ---
        toast = NewText("Aviso", canvasRect, 30, TextAnchor.MiddleCenter);
        toast.fontStyle = FontStyle.Bold;
        Place(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1300f, 130f));
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;

        // --- Ficha / diálogo ---
        RectTransform info = NewPanel("Ficha", canvasRect, new Color(0.05f, 0.1f, 0.06f, 0.88f));
        Place(info, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(1000f, 290f), new Vector2(0.5f, 0f));
        infoTitle = NewText("Titulo", info, 32, TextAnchor.UpperLeft);
        infoTitle.fontStyle = FontStyle.Bold;
        infoTitle.color = new Color(1f, 0.9f, 0.55f);
        Place(infoTitle.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -18f), new Vector2(940f, 44f), new Vector2(0f, 1f));
        infoBody = NewText("Texto", info, 24, TextAnchor.UpperLeft);
        Place(infoBody.rectTransform, new Vector2(0f, 1f), new Vector2(28f, -68f), new Vector2(944f, 180f), new Vector2(0f, 1f));
        infoHint = NewText("Pista", info, 18, TextAnchor.LowerRight);
        infoHint.color = new Color(1f, 1f, 1f, 0.6f);
        Place(infoHint.rectTransform, new Vector2(1f, 0f), new Vector2(-20f, 12f), new Vector2(400f, 26f), new Vector2(1f, 0f));
        infoPanel = info.gameObject;
        infoRect = info;
        infoBodyRect = infoBody.rectTransform;
        infoBody.supportRichText = true;
        infoPanel.SetActive(false);

        // --- Tarjeta ---
        RectTransform card = NewPanel("Tarjeta", canvasRect, new Color(0.97f, 0.96f, 0.9f, 0.96f));
        Place(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 300f));
        Text cardTitle = NewText("Titulo", card, 30, TextAnchor.UpperCenter);
        cardTitle.text = $"TARJETA · {clubName.ToUpper()}";
        cardTitle.color = new Color(0.1f, 0.35f, 0.15f);
        cardTitle.fontStyle = FontStyle.Bold;
        Place(cardTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(860f, 40f), new Vector2(0.5f, 1f));
        scorecardText = NewText("Texto", card, 24, TextAnchor.UpperLeft);
        scorecardText.color = new Color(0.1f, 0.1f, 0.1f);
        Place(scorecardText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(820f, 200f), new Vector2(0.5f, 1f));
        scorecardPanel = card.gameObject;
        scorecardPanel.SetActive(false);

        // --- Ayuda ---
        RectTransform help = NewPanel("Ayuda", canvasRect, new Color(0f, 0f, 0f, 0.72f));
        Place(help, new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(1180f, 320f), new Vector2(0f, 0f));
        helpText = NewText("Texto", help, 20, TextAnchor.UpperLeft);
        helpText.supportRichText = true;
        Stretch(helpText.rectTransform, 16f);
        helpPanel = help.gameObject;

        // --- Pausa ---
        RectTransform pause = NewPanel("Pausa", canvasRect, new Color(0f, 0f, 0f, 0.62f));
        pause.anchorMin = Vector2.zero; pause.anchorMax = Vector2.one; pause.offsetMin = pause.offsetMax = Vector2.zero;
        pausePanel = pause.gameObject;
        Text pt = NewText("Titulo", pause, 64, TextAnchor.MiddleCenter);
        pt.text = "PAUSA";
        pt.fontStyle = FontStyle.Bold;
        Place(pt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), new Vector2(800f, 90f));
        Text sub = NewText("Sub", pause, 24, TextAnchor.MiddleCenter);
        sub.text = clubName + "  ·  haz clic en «Jugar» para capturar el ratón";
        Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 195f), new Vector2(1200f, 40f));

        Button(pause, "Jugar", new Vector2(0f, 110f), () => FirstPersonController.SetCursorLocked(true));
        pauseSens = Button(pause, "", new Vector2(0f, 30f), null);
        Button(pause, "-", new Vector2(-330f, 30f), () => { GameSettings.SetSensitivity(GameSettings.Sensitivity * 0.85f); RefreshPauseTexts(); }, 70f);
        Button(pause, "+", new Vector2(330f, 30f), () => { GameSettings.SetSensitivity(GameSettings.Sensitivity * 1.18f); RefreshPauseTexts(); }, 70f);
        pauseShake = Button(pause, "", new Vector2(0f, -50f), () => { GameSettings.SetScreenShake(!GameSettings.ScreenShake); RefreshPauseTexts(); });
        Button(pause, "Ver ayuda (H)", new Vector2(0f, -130f), () => ShowHelp(true));
        pausePanel.SetActive(false);
    }

    // ---------- Utilidades de construcción ----------
    Text NewText(string name, Transform parent, int size, TextAnchor anchor)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.transform.SetParent(parent, false);
        Text t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = anchor;
        t.color = Color.white;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        go.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        go.GetComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
        return t;
    }

    Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    RectTransform NewPanel(string name, Transform parent, Color color)
    {
        Image img = NewImage(name, parent, null, color);
        return img.rectTransform;
    }

    Text Button(RectTransform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick, float width = 560f)
    {
        RectTransform r = NewPanel("Boton_" + label, parent, new Color(0.12f, 0.35f, 0.18f, 0.95f));
        Place(r, new Vector2(0.5f, 0.5f), pos, new Vector2(width, 62f));
        Image img = r.GetComponent<Image>();
        img.raycastTarget = onClick != null;
        if (onClick != null)
        {
            Button b = r.gameObject.AddComponent<Button>();
            ColorBlock cb = b.colors;
            cb.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
            cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            b.colors = cb;
            b.onClick.AddListener(onClick);
            b.onClick.AddListener(() => GameAudio.PlayUI(GameAudio.Sfx.Click, 0.4f));
        }
        Text t = NewText("Texto", r, 26, TextAnchor.MiddleCenter);
        t.text = label;
        Stretch(t.rectTransform, 0f);
        return t;
    }

    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot ?? new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    static void Stretch(RectTransform r, float margin)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(margin, margin);
        r.offsetMax = new Vector2(-margin, -margin);
    }

    /// <summary>Sprite generado por código a partir de una función de cobertura (sin texturas externas).</summary>
    static Sprite MakeSprite(int size, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[size * size];
        float h = size * 0.5f - 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x - h, y - h)));
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
