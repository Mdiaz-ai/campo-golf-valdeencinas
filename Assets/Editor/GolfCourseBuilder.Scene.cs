using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>Monta la escena colocando instancias de los prefabs sobre el plano.</summary>
public static partial class GolfCourseBuilder
{
    static Transform tEntorno, tCampo, tEdificios, tInteraccion, tJuego, tZonas;
    static readonly List<Vector3> trees = new List<Vector3>();

    static void BuildScene()
    {
        trees.Clear();
        tEntorno = Empty("Entorno", null, Vector3.zero).transform;
        tCampo = Empty("Campo", null, Vector3.zero).transform;
        tEdificios = Empty("Edificios", null, Vector3.zero).transform;
        tInteraccion = Empty("Interacciones", null, Vector3.zero).transform;
        tJuego = Empty("Juego", null, Vector3.zero).transform;
        tZonas = Empty("Zonas", null, Vector3.zero).transform;

        Lighting();
        BuildTerrain(tEntorno);
        SurfaceZones();
        Lake();
        HoleData[] holes = Holes();
        PuttingGreen();
        ClubHouse();
        Cabin();
        FenceAndBounds();
        Decoration();
        Trees();
        Areas();
        GameSystems(holes);
        MapLabels();
    }

    struct HoleData { public HoleDefinition def; public Transform tee; }

    // =====================================================================
    static void Lighting()
    {
        GameObject cam = GameObject.Find("Main Camera");
        if (cam != null) Object.DestroyImmediate(cam);
        GameObject sunGo = GameObject.Find("Directional Light");
        if (sunGo == null) { sunGo = new GameObject("Directional Light"); sunGo.AddComponent<Light>().type = LightType.Directional; }
        sunGo.name = "Sol";
        sunGo.transform.SetParent(tEntorno, false);
        Light sun = sunGo.GetComponent<Light>();
        RenderSettings.sun = sun;
        SkyAndSun(sun);
    }

    static void SurfaceZones()
    {
        foreach (var z in zones)
        {
            var go = Empty("Zona_" + z.name, tZonas, z.a, z.shape == ZoneShape.Ellipse ? z.yaw : 0f);
            SurfaceZone sz = go.AddComponent<SurfaceZone>();
            sz.surface = z.surface;
            sz.shape = z.shape;
            sz.radii = z.radii;
            sz.end = z.b;
            sz.radius = z.radius;
        }
    }

    static void Lake()
    {
        Vector3 c = CourseLayout.LakeCenter;
        Vector2 r = CourseLayout.LakeRadii;
        GameObject water = Place("Lago", tCampo, new Vector3(c.x, CourseLayout.WaterLevel, c.z), CourseLayout.LakeYaw);
        water.transform.localScale = new Vector3(r.x * 2.3f, 0.005f, r.y * 2.3f);
        Record(water);

        GameObject fountain = Place("Fuente", tCampo, new Vector3(c.x, CourseLayout.WaterLevel - 0.1f, c.z));
        var plaque = Place("Cartel_Info", tInteraccion, OnGround(6.6f, 9f), -70f, "Cartel_Fuente");
        SetInfo(plaque, "La Fuente de la Encina", "Construida en 1987 con piedra de la antigua casa de labor.\nEl chorro es el hito del campo: se ve desde la terraza y desde las dos salidas.\n\nEl lago es un obstáculo de agua: si tu bola cae dentro, +1 golpe y repites desde donde golpeaste.", "leer", "FUENTE");

        // Puente: punto de Steiner (atajo) sobre el lago
        Vector3 a = CourseLayout.BridgeA, b = CourseLayout.BridgeB;
        GameObject bridge = Place("Puente_Madera", tCampo, (a + b) * 0.5f, CourseLayout.YawTo(a, b));
        var bsign = Place("Cartel_Info", tInteraccion, OnGround(a.x - 1.8f, a.z + 1.2f), CourseLayout.YawTo(a, b) + 180f, "Cartel_Puente");
        SetInfo(bsign, "Puente de los Socios", "Atajo de madera sobre el lago: une la salida del Hoyo 2 con su green sin rodear el agua.\nCuidado: si la bola golpea el puente, rebota.", "leer", "PUENTE");

        // Muros invisibles en la orilla para que el jugador no se meta en el agua (las bolas los atraviesan)
        var blockers = Empty("Orilla_Bloqueo", tCampo, Vector3.zero).transform;
        Quaternion rot = Quaternion.Euler(0f, CourseLayout.LakeYaw, 0f);
        int n = 28;
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n * Mathf.PI * 2f, t1 = (i + 1) / (float)n * Mathf.PI * 2f;
            Vector3 p0 = c + rot * new Vector3(Mathf.Cos(t0) * r.x * 0.97f, 0, Mathf.Sin(t0) * r.y * 0.97f);
            Vector3 p1 = c + rot * new Vector3(Mathf.Cos(t1) * r.x * 0.97f, 0, Mathf.Sin(t1) * r.y * 0.97f);
            Vector3 mid = (p0 + p1) * 0.5f;
            if (SurfaceZone.CapsuleDistance(a, b, mid) < 2.2f) continue;
            var go = new GameObject("Bloqueo_" + i) { layer = Layers.PlayerBlocker };
            go.transform.SetParent(blockers, false);
            go.transform.SetPositionAndRotation(new Vector3(mid.x, 0f, mid.z), Quaternion.LookRotation(p1 - p0));
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.3f, 4f, Vector3.Distance(p0, p1) + 0.3f);
        }
    }

    static HoleData[] Holes()
    {
        var result = new HoleData[CourseLayout.Holes.Length];
        var parent = Empty("Hoyos", tJuego, Vector3.zero).transform;
        for (int i = 0; i < CourseLayout.Holes.Length; i++)
        {
            var h = CourseLayout.Holes[i];
            float len = Vector2.Distance(new Vector2(h.tee.x, h.tee.z), new Vector2(h.cup.x, h.cup.z));
            var holeGo = Empty($"Hoyo_{h.number}", parent, Vector3.zero);
            HoleDefinition def = holeGo.AddComponent<HoleDefinition>();
            def.number = h.number;
            def.par = h.par;
            def.holeName = h.name;

            GameObject tee = Place("Tee_Salida", tCampo, OnGround(h.tee.x, h.tee.z), CourseLayout.YawTo(h.tee, h.cup), $"Salida_Hoyo_{h.number}");
            tee.GetComponent<TeeBox>().holeIndex = i;
            foreach (Text t in tee.GetComponentsInChildren<Text>(true)) t.text = $"HOYO {h.number}\n<size=10>«{h.name}» · Par {h.par} · {len:0} m</size>";
            Record(tee);
            def.tee = tee.transform;

            GameObject flag = Place("Bandera_Hoyo", tCampo, OnGround(h.cup.x, h.cup.z), 0f, $"Bandera_Hoyo_{h.number}");
            HoleCup cup = flag.GetComponent<HoleCup>();
            cup.label = $"Hoyo {h.number}";
            Record(flag);
            def.cup = cup;

            // Cartel con consejo junto a la salida
            Vector3 back = h.tee - CourseLayout.Dir(h.tee, h.cup) * 3.5f + Vector3.Cross(Vector3.up, CourseLayout.Dir(h.tee, h.cup)) * -3f;
            var sign = Place("Cartel_Info", tInteraccion, OnGround(back.x, back.z), CourseLayout.YawTo(h.tee, h.cup), $"Cartel_Hoyo_{h.number}");
            SetInfo(sign, $"Hoyo {h.number} · «{h.name}»", $"Par {h.par} · {len:0} m hasta la bandera.\n{h.tip}\n\nPon la bola en el tee con E sobre las marcas azules. Luego mira la bola, mantén el clic y suéltalo.", "leer", $"HOYO {h.number}");

            result[i] = new HoleData { def = def, tee = tee.transform };
        }
        return result;
    }

    static void PuttingGreen()
    {
        foreach (Vector3 p in CourseLayout.PracticeCups)
        {
            GameObject flag = Place("Bandera_Practica", tCampo, OnGround(p.x, p.z), 0f);
            flag.GetComponent<HoleCup>().label = "Prácticas";
            Record(flag);
        }
        Place("Cesta_Bolas", tInteraccion, OnGround(18.6f, -21.5f), 90f);
        var sign = Place("Cartel_Info", tInteraccion, OnGround(18.2f, -26.5f), -90f, "Cartel_Putting");
        var golfer = Place("NPC_Golfista", tInteraccion, OnGround(19.6f, -24.4f), -90f, "Ramon_Golfista");
        var gd = golfer.GetComponent<NpcDialogue>();
        gd.npcName = "Ramón (socio)";
        gd.greetings = new[] { "¡Hombre! ¿Vienes a practicar? Yo llevo aquí desde las nueve.", "Shhh... que estoy concentrado. Bueno, venga, dime." };
        gd.topics = new[]
        {
            new NpcDialogue.DialogueTopic { question = "¿Algún truco para el putt?", answers = new[] { "Mira la bola, no el hoyo. Y el golpe, suave y largo, como un péndulo.", "En el green, menos fuerza de la que crees. Siempre." } },
            new NpcDialogue.DialogueTopic { question = "¿Qué tal el hoyo 2?", answers = new[] { "El del lago... Yo he regalado allí más bolas que a mis nietos.", "Apunta a la derecha de la fuente. Si te quedas corto, al agua." } },
            new NpcDialogue.DialogueTopic { question = "¿Es verdad lo del hoyo en uno de Paco?", answers = new[] { "Eso dice él. Yo no estaba. Nadie estaba, curiosamente.", "Tiene hasta la fecha apuntada en el servilletero. Saca tú tus conclusiones." } },
        };
        gd.farewells = new[] { "¡Que vaya bien la vuelta!", "Venga, y no le pegues muy fuerte." };
        gd.danceLines = new[] { "¿Bailar? A mi edad, solo el swing. Mira, mira..." };
        golfer.GetComponent<NpcAnimator>().displayName = "Ramón";
        Record(golfer);
        SetInfo(sign, "Putting green", "Zona de prácticas: saca bolas de la cesta (E) y prueba el putter en los tres hoyos con bandera amarilla.\nLas bolas de prácticas no cuentan golpes; cuando entran o se pierden vuelven solas a la cesta (object pooling).", "leer", "PRÁCTICAS");
    }

    // =====================================================================
    //  Edificios
    // =====================================================================
    static string WallPrefab(char code, bool wood)
    {
        string s = wood ? "_Madera" : "";
        switch (code)
        {
            case 'W': return $"Pared{s}_2m";
            case 'V': return $"Pared{s}_Ventana_2m";
            case 'D': case 'L': return $"Pared{s}_Puerta_2m";
            case 'O': return $"Pared{s}_Hueco_2m";
            default: return null;
        }
    }

    static Transform BuildBuilding(CourseLayout.Building b)
    {
        Transform root = Empty(b.name, tEdificios, Vector3.zero).transform;
        Vector3 o = b.origin;
        float W = b.Width, D = b.Depth;

        // Cimentación (zócalo de piedra)
        float bottom = -0.8f, top = o.y - 0.2f;
        Box("Cimentacion", root, new Vector3(o.x + W / 2f, (bottom + top) / 2f, o.z + D / 2f), new Vector3(W + 0.25f, top - bottom, D + 0.25f), "Piedra");

        // Suelos (un módulo por celda)
        var floors = Empty("Suelos", root, Vector3.zero).transform;
        foreach (var room in b.rooms)
            for (int i = room.i0; i <= room.i1; i++)
                for (int j = room.j0; j <= room.j1; j++)
                    Place(room.floor == "wood" ? "Suelo_Madera_2x2" : "Suelo_Baldosa_2x2", floors, b.Cell(i + 0.5f, j + 0.5f));

        // Paredes exteriores e interiores
        var walls = Empty("Paredes", root, Vector3.zero).transform;
        void Segments(string pattern, System.Func<int, Vector3> pos, float yaw)
        {
            for (int k = 0; k < pattern.Length; k++)
            {
                string prefab = WallPrefab(pattern[k], b.wood);
                if (prefab == null) continue;
                GameObject w = Place(prefab, walls, pos(k), yaw);
                if (pattern[k] == 'L')
                {
                    Door d = w.GetComponent<Door>();
                    d.locked = true;
                    d.lockedMessage = "Cerrada con llave.";
                    Record(w);
                }
            }
        }
        Segments(b.south, k => b.Cell(k + 0.5f, 0), 0f);
        Segments(b.north, k => b.Cell(k + 0.5f, b.nz), 180f);
        Segments(b.west, k => b.Cell(0, k + 0.5f), 90f);
        Segments(b.east, k => b.Cell(b.nx, k + 0.5f), -90f);
        foreach (var iw in b.interior)
        {
            if (iw.alongX) Segments(iw.pattern, k => b.Cell(iw.from + k + 0.5f, iw.line), 0f);
            else Segments(iw.pattern, k => b.Cell(iw.line, iw.from + k + 0.5f), 90f);
        }

        // Pilares de esquina
        string pillar = b.wood ? "Pilar_Madera_Esquina" : "Pilar_Esquina";
        foreach (var (ci, cj) in new[] { (0, 0), (b.nx, 0), (0, b.nz), (b.nx, b.nz) })
            Place(pillar, walls, b.Cell(ci, cj));

        // Cubierta (capa Roof: el minimapa no la dibuja)
        var roof = Empty("Cubierta", root, Vector3.zero).transform;
        for (int i = 0; i < b.nx; i++)
            for (int j = 0; j < b.nz; j++)
                Place(b.wood ? "Techo_Madera_2x2" : "Techo_2x2", roof, b.Cell(i + 0.5f, j + 0.5f) + Vector3.up * b.wallHeight);
        GameObject cornice = Box("Cornisa", roof, new Vector3(o.x + W / 2f, o.y + b.wallHeight + 0.3f, o.z + D / 2f), new Vector3(W + 0.8f, 0.2f, D + 0.8f), b.wood ? "MaderaOscura" : "Teja");
        cornice.layer = Layers.Roof;

        // Zonas con nombre (para "¿dónde estoy?")
        foreach (var room in b.rooms)
        {
            Vector3 a = b.Cell(room.i0, room.j0), c = b.Cell(room.i1 + 1, room.j1 + 1);
            Area(room.name, b.name, (a + c) * 0.5f + Vector3.up * 1.5f, new Vector3(c.x - a.x, 3.6f, c.z - a.z), false);
        }
        Area(b.name, "", new Vector3(o.x + W / 2f, o.y + 1.5f, o.z + D / 2f), new Vector3(W + 0.4f, 3.6f, D + 0.4f), false);
        return root;
    }

    static void ClubHouse()
    {
        var b = CourseLayout.ClubHouse();
        Transform root = BuildBuilding(b);
        float y = b.origin.y;
        var mob = Empty("Mobiliario", root, Vector3.zero).transform;

        // Accesos: rampa accesible en la puerta principal, escalones a la terraza y a la salida lateral
        Place("Rampa_2m", root, new Vector3(-1f, 0f, -30.1f), 0f);
        Place("Rampa_2m", root, new Vector3(1f, 0f, -30.1f), 0f);
        Place("Escalones_2m", root, new Vector3(10.1f, 0f, -21f), -90f);
        WorldText(root, "CASA CLUB", new Vector3(0f, y + 3.55f, -30.45f), Vector3.zero, new Vector2(4f, 0.6f), 40, new Color(0.15f, 0.3f, 0.18f));

        // Terraza
        var terrace = Empty("Terraza", root, Vector3.zero).transform;
        Rect tr = CourseLayout.ClubTerrace;
        for (float x = tr.xMin + 1f; x < tr.xMax; x += 2f)
            for (float z = tr.yMin + 1f; z < tr.yMax; z += 2f)
                Place("Tarima_2x2", terrace, new Vector3(x, y, z));
        Box("Zocalo_Terraza", terrace, new Vector3(tr.center.x, (y - 0.2f - 0.6f) / 2f, tr.center.y), new Vector3(tr.width, y - 0.2f + 0.6f, tr.height), "Piedra");
        Place("Escalones_2m", terrace, new Vector3(0f, 0f, tr.yMax), 180f);
        foreach (float x in new[] { -5f, 5f })
        {
            Place("Mesa", terrace, new Vector3(x, y, -16f));
            Place("Sombrilla", terrace, new Vector3(x, y, -16f));
            Place("Silla", terrace, new Vector3(x - 0.8f, y, -16f), 90f);
            Place("Silla", terrace, new Vector3(x + 0.8f, y, -16f), -90f);
        }
        var plan = Place("Cartel_Info", tInteraccion, new Vector3(-7.2f, y, -14.5f), 0f, "Cartel_Plano");
        SetInfo(plan, "Plano del campo", "Recorrido: Casa club → Hoyo 1 «El Encinar» (oeste) → La Cabaña → Hoyo 2 «La Fuente» (cruza el lago) → vuelta a esta terraza.\nAtajo: el Puente de los Socios, sobre el lago.\nHitos para orientarte: el chorro de la fuente y el mástil verde del club.\n\nM: mapa grande · Teclas 1-7: viaje rápido · B: ir a tu bola", "leer", "PLANO");
        Place("Mastil_Club", tCampo, new Vector3(10f, 0f, -14.5f));

        // --- Recepción ---
        Place("Mostrador_2m", mob, new Vector3(-1.5f, y, -26.3f), 180f);
        var lucia = Place("NPC_Recepcionista", tInteraccion, new Vector3(-1.5f, y, -25.3f), 180f, "Lucia_Recepcion");
        var rec = lucia.GetComponent<ReceptionistNpc>();
        rec.npcName = "Lucía (Recepción)";
        rec.missionLines = new[]
        {
            "¡Hola, bienvenido al Club de Golf Valdeencinas! Soy Lucía, de recepción.",
            "Hoy tenemos abierto el recorrido corto: dos hoyos de par 3. La salida del Hoyo 1 está saliendo por la terraza, hacia el oeste.",
            "Para empezar un hoyo, ponte junto a las marcas azules de la salida y pulsa E. Luego mira la bola, mantén el clic y suéltalo.",
            "Cuando termines los dos hoyos, tráeme la tarjeta (Tab para verla) y te llevas una sorpresa."
        };
        rec.linesDuringRound = new[] { "¿Qué tal va la vuelta? Si pierdes de vista la bola, pulsa B y te llevo hasta ella.", "Recuerda: termina los dos hoyos y vuelve a recepción con la tarjeta. Tab para verla." };
        rec.greetings = new[] { "¡Hola otra vez! ¿En qué te puedo ayudar?", "Dime, ¿qué necesitas?" };
        rec.topics = new[]
        {
            new NpcDialogue.DialogueTopic { question = "¿Dónde está el bar?", answers = new[] { "El Hoyo 19 está al fondo a la derecha, pasando el arco. Paco te pone un café o una caña.", "Al fondo, a la derecha. Y si estás entre los dos hoyos, La Cabaña de Marta." } },
            new NpcDialogue.DialogueTopic { question = "¿Puedo coger un carrito?", answers = new[] { "¡Claro! Están aparcados junto a la tienda, en el lado oeste. Súbete con E y conduce con WASD. Solo por los caminos, ¿eh?" } },
            new NpcDialogue.DialogueTopic { question = "¿Qué hay en la tienda?", answers = new[] { "Palos, bolas y la gorra del club. Puedes coger los palos para verlos, pero déjalos en su sitio, que nos conocemos." } },
        };
        rec.farewells = new[] { "¡Que disfrutes del campo!", "¡Hasta luego, buen juego!" };
        rec.danceLines = new[] { "¿Aquí, en recepción? Bueno... diez segundos y como si no hubiera pasado nada." };
        lucia.GetComponent<NpcAnimator>().displayName = "Lucía";
        GameObject trophy = Place("Trofeo", tInteraccion, new Vector3(-1.5f, y + 1.11f, -26.3f));
        rec.trophy = trophy;
        Record(lucia);
        var bell = Place("Timbre", tInteraccion, new Vector3(-0.85f, y + 1.1f, -26.45f), 0f);
        var sb = bell.GetComponent<ServiceBell>();
        sb.attendant = lucia.GetComponent<NpcAnimator>();
        sb.attendantName = "Lucía";
        Record(bell);
        var board = Place("Cartel_Info", tInteraccion, new Vector3(3.2f, y, -25f), 225f, "Tablon_Club");
        SetInfo(board, "Tablón del club", "· Torneo social: sábado a las 10:00.\n· Se ruega reparar los piques en el green y rastrillar los bunkers.\n· Carritos: solo por los caminos.\n· El bar «Hoyo 19» abre hasta las 22:00 y La Cabaña hasta el atardecer.", "leer", "TABLÓN");
        Place("Maceta", mob, new Vector3(-3.4f, y, -29.4f));
        Place("Maceta", mob, new Vector3(3.4f, y, -29.4f));
        Place("Lampara_Techo", mob, new Vector3(0f, y + 3f, -27f));

        // --- Tienda ---
        Place("Estanteria", mob, new Vector3(-9.6f, y, -26f), -90f);
        Place("Estanteria", mob, new Vector3(-7f, y, -24.4f), 0f);
        Place("Mostrador_2m", mob, new Vector3(-8f, y, -28.4f), 180f);
        foreach (float z in new[] { -26.6f, -25.4f })
        {
            var club = Place("Palo_Golf", tInteraccion, new Vector3(-9.5f, y + 0.75f, z));
            club.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Record(club);
        }
        var price = Place("Cartel_Info", tInteraccion, new Vector3(-5f, y, -25f), 45f, "Cartel_Tienda");
        SetInfo(price, "Tienda del club", "Wedge Valdeencinas ........ 89 €\nCaja de 12 bolas ............ 25 €\nGorra del club ................ 18 €\nGuante ............................ 15 €\n\nPuedes coger los palos para verlos (E), pero déjalos en su sitio.", "leer", "TIENDA");
        Place("Lampara_Techo", mob, new Vector3(-7f, y + 3f, -27f));

        // --- Secretaría ---
        Place("Escritorio", mob, new Vector3(8f, y, -28.5f), 90f);
        var pc = Place("Ordenador", tInteraccion, new Vector3(7.8f, y + 0.76f, -28.5f), 90f, "Ordenador_Reservas");
        var ip = pc.GetComponent<InfoPoint>();
        ip.title = "Reservas de hoy";
        ip.body = "10:00  Grupo 1 · Sistemas Interactivos (UPM)\n12:30  Torneo social (aplazado por viento)\n17:00  Clase de iniciación\n\nNota de secretaría: pedir más bolas para la cesta de prácticas.";
        Record(pc);
        Place("Silla", mob, new Vector3(8.9f, y, -28.5f), -90f);
        var cabinet = Place("Taquilla", tInteraccion, new Vector3(9.4f, y, -24.4f), 0f, "Archivador");
        var cd = cabinet.GetComponent<Door>();
        cd.label = "archivador";
        cd.locked = true;
        cd.lockedMessage = "El archivador de secretaría está cerrado con llave.";
        Record(cabinet);
        Place("Lampara_Techo", mob, new Vector3(7f, y + 3f, -27f));

        // --- Vestuarios ---
        for (int k = 0; k < 6; k++)
        {
            var locker = Place("Taquilla", tInteraccion, new Vector3(-9.5f + k * 0.65f, y, -18.4f), 0f, $"Taquilla_{k + 1}");
            Door d = locker.GetComponent<Door>();
            d.label = $"taquilla {k + 1}";
            if (k == 4) { d.locked = true; d.lockedMessage = "Taquilla 5: ocupada. Tiene una pegatina que dice «hoyo en uno 2019»."; }
            Record(locker);
            if (k == 2) Place("Toalla", tInteraccion, new Vector3(-9.5f + k * 0.65f, y + 0.2f, -18.4f));
        }
        Place("Banco", mob, new Vector3(-6f, y, -21.2f), 180f);
        Place("Lavabo", tInteraccion, new Vector3(-9.72f, y, -23.1f), 90f);
        var rules = Place("Cartel_Info", tInteraccion, new Vector3(-3f, y, -23f), 135f, "Cartel_Vestuarios");
        SetInfo(rules, "Normas del vestuario", "Taquillas libres: 1 a 4 y 6. La 5 es de un socio.\nNo dejes objetos de valor y cierra la puerta al salir.", "leer", "VESTUARIO");
        Place("Lampara_Techo", mob, new Vector3(-6f, y + 3f, -21f));

        // --- Bar «Hoyo 19» ---
        foreach (float x in new[] { 4f, 6f, 8f }) Place("Barra_Bar_2m", mob, new Vector3(x, y, -22.6f), 180f);
        Place("Mueble_Trasbarra", mob, new Vector3(6.1f, y, -23.7f), 0f);
        Place("Botellero", mob, new Vector3(6.1f, y, -23.88f), 180f);
        var coffee = Place("Cafetera", tInteraccion, new Vector3(4.3f, y + 0.91f, -23.72f), 0f);
        Place("Grifo_Bar", tInteraccion, new Vector3(7.6f, y + 0.91f, -23.66f), 0f, "Fregadero_Bar");
        var beer = Place("Grifo_Cerveza", tInteraccion, new Vector3(7.1f, y + 1.1f, -22.72f), 0f);
        Place("Caja_Registradora", tInteraccion, new Vector3(8.6f, y + 1.1f, -22.7f), 180f);
        var cola = Place("Nevera_Refrescos_Cola", tInteraccion, new Vector3(3.45f, y + 1.1f, -22.7f), 180f);
        Place("Servilletero", tInteraccion, new Vector3(4.9f, y + 1.1f, -22.45f), 0f);
        Place("Servilletero", tInteraccion, new Vector3(-0.6f, y + 0.76f, -20.4f), 30f);
        var serve = Empty("Punto_Servir", root, new Vector3(5.7f, y + 1.11f, -22.42f));

        var paco = Place("NPC_Camarero", tInteraccion, new Vector3(6f, y, -23.2f), 0f, "Paco_Camarero");
        var pd = paco.GetComponent<NpcDialogue>();
        pd.npcName = "Paco (Bar Hoyo 19)";
        pd.greetings = new[]
        {
            "¡Buenas! Esto es el Hoyo 19: aquí se celebran los birdies y se olvidan los bogeys. ¿Qué te pongo?",
            "¡Hombre, otra vez por aquí! ¿Qué va a ser?",
            "Pasa, pasa, que hoy la caña está como nunca."
        };
        pd.topics = new[]
        {
            new NpcDialogue.DialogueTopic { question = "¿Algún consejo para el campo?", answers = new[]
            {
                "En el green el palo es el putter, no hace falta darle fuerte. Fíjate en la barra de potencia.",
                "En el hoyo 2 el lago se traga más bolas que yo cafés. Apunta a la derecha de la fuente.",
                "Si la bola se te va lejos, pulsa B y apareces a su lado. Eso no lo tenían en mis tiempos."
            } },
            new NpcDialogue.DialogueTopic { question = "¿Qué tal el día?", answers = new[]
            {
                "Tranquilo. Ramón lleva toda la mañana en el putting green y aún no la ha metido.",
                "Bien, bien. Mira, ahí tienes a Andrés y a Clara, que vienen todos los días después de jugar."
            } },
            new NpcDialogue.DialogueTopic { question = "¿Cómo funciona la gramola?", answers = new[] { "Dale con E. La segunda canción es la mía favorita. La tele también funciona: el canal de golf, el tiempo... y la teletienda, por desgracia." } },
            new NpcDialogue.DialogueTopic { question = "¿Te hago la cuenta?", answers = new[] { $"Se paga en la caja, al final de la barra. Ahora mismo me debes lo que hayas pedido; mira la pantallita." } },
        };
        pd.drinks = new[]
        {
            new NpcDialogue.DrinkOrder { label = "Un café", source = coffee.GetComponent<ItemDispenser>(), price = 1.5f, line = "Un café, recién hecho. ¡Que quema!" },
            new NpcDialogue.DrinkOrder { label = "Una caña", source = beer.GetComponent<ItemDispenser>(), price = 2.5f, line = "Una caña bien tirada. ¡Salud!" },
            new NpcDialogue.DrinkOrder { label = "Un refresco de cola", source = cola.GetComponent<ItemDispenser>(), price = 2.2f, line = "Tu refresco, fresquito de la nevera." },
        };
        pd.serveSpot = serve.transform;
        pd.farewells = new[] { "¡Hasta luego! Y a por ese birdie.", "¡Venga, que vaya bien!" };
        pd.danceLines = new[] { "¿Bailar yo? Bueno, pero solo porque está sonando la gramola..." };
        paco.GetComponent<NpcAnimator>().displayName = "Paco";
        Record(paco);

        foreach (float x in new[] { 4.5f, 6f, 7.5f }) Place("Taburete", mob, new Vector3(x, y, -21.75f), 180f);

        // Mesa de la tele (libre para el jugador) y mesa de los clientes
        Place("Mesa", mob, new Vector3(-0.6f, y, -20.4f));
        Place("Silla", mob, new Vector3(-1.4f, y, -20.4f), 90f);
        Place("Silla", mob, new Vector3(0.2f, y, -20.4f), -90f);
        Vector3 t2 = new Vector3(8.2f, y, -19.4f);
        Place("Mesa", mob, t2);
        var chairA = Place("Silla", mob, t2 + new Vector3(-0.8f, 0, 0), 90f);
        var chairB = Place("Silla", mob, t2 + new Vector3(0.8f, 0, 0), -90f);
        foreach (var ch in new[] { chairA, chairB }) { ch.GetComponent<Seat>().occupiedByNpc = true; Record(ch); }
        Place("Cana_Cerveza", tInteraccion, t2 + new Vector3(-0.25f, 0.76f, 0.15f), 0f, "Cana_Andres");
        Place("Taza_Cafe", tInteraccion, t2 + new Vector3(0.25f, 0.76f, -0.1f), 0f, "Cafe_Clara");

        var andres = Place("NPC_Cliente_A", tInteraccion, t2 + new Vector3(-0.8f, 0, 0), 90f, "Andres_Cliente");
        var ad = andres.GetComponent<NpcDialogue>();
        ad.npcName = "Andrés (socio)";
        ad.greetings = new[] { "¿Qué pasa? Aquí, recuperándome del hoyo 2.", "¡Buenas! Siéntate si quieres, hay sitio en la otra mesa." };
        ad.topics = new[]
        {
            new NpcDialogue.DialogueTopic { question = "¿Qué tal te ha ido?", answers = new[] { "Tres bolas al lago. Tres. La fuente me tiene manía.", "Par en el 1 y un desastre en el 2. Lo normal." } },
            new NpcDialogue.DialogueTopic { question = "¿Recomiendas algo del bar?", answers = new[] { "La caña de Paco. Y el pincho de tortilla, si queda.", "El café es de los buenos. Pídeselo a Paco en la barra." } },
        };
        ad.farewells = new[] { "¡Suerte en el lago!" };
        ad.danceLines = new string[0];
        Record(andres);
        var clara = Place("NPC_Cliente_B", tInteraccion, t2 + new Vector3(0.8f, 0, 0), -90f, "Clara_Cliente");
        var cd2 = clara.GetComponent<NpcDialogue>();
        cd2.npcName = "Clara (socia)";
        cd2.greetings = new[] { "¡Hola! ¿Eres nuevo en el club? Ya verás qué bien se está aquí.", "Hola, hola. ¿Has visto la tele? Están echando el hoyo 2." };
        cd2.topics = new[]
        {
            new NpcDialogue.DialogueTopic { question = "¿Cuál es tu hoyo favorito?", answers = new[] { "El 1, el del encinar. Es corto pero muy bonito, con la sombra de los árboles.", "El 2. Me encanta sufrir, ya ves." } },
            new NpcDialogue.DialogueTopic { question = "¿Qué hay para hacer por aquí?", answers = new[] { "Puedes practicar en el putting green, coger un carrito o tomarte algo en La Cabaña.", "Tirar latas a la papelera desde lejos. Andrés lleva cinco canastas." } },
        };
        cd2.farewells = new[] { "¡Hasta luego!", "¡Que te diviertas!" };
        cd2.danceLines = new string[0];
        Record(clara);

        var tv = Place("Television", tInteraccion, new Vector3(-1.87f, y + 1.95f, -20.5f), -90f, "Television_Bar");
        Place("Cuadro_Hoyo1", tInteraccion, new Vector3(-1.88f, y + 1.65f, -22.6f), -90f);
        Place("Cuadro_Cabana", tInteraccion, new Vector3(9.0f, y + 1.65f, -18.13f), 0f);
        Place("Pizarra_Menu", tInteraccion, new Vector3(2.85f, y + 1.9f, -23.87f), 180f);
        Place("Gramola", tInteraccion, new Vector3(-1.35f, y, -23.35f), -135f);
        Place("Papelera", tInteraccion, new Vector3(-1.55f, y, -18.5f), 0f, "Papelera_Bar");

        var lamps = new List<GameObject>();
        foreach (float x in new[] { 4.2f, 6f, 7.8f }) lamps.Add(Place("Lampara_Colgante", mob, new Vector3(x, y + 3f, -22.6f)));
        lamps.Add(Place("Lampara_Techo", mob, new Vector3(-0.6f, y + 3f, -20.6f)));
        lamps.Add(Place("Lampara_Techo", mob, new Vector3(8.2f, y + 3f, -19.6f)));
        var sw = Place("Interruptor", tInteraccion, new Vector3(2.3f, y + 1.25f, -23.88f), 180f, "Interruptor_Bar");
        ConfigureSwitch(sw, "las luces del bar", lamps.ToArray());
        WorldText(root, "BAR · HOYO 19", new Vector3(6f, y + 2.55f, -23.85f), new Vector3(0, 180, 0), new Vector2(3.6f, 0.4f), 30, new Color(1f, 0.85f, 0.5f));
        var menu = Place("Cartel_Info", tInteraccion, new Vector3(9.3f, y, -18.8f), 135f, "Carta_Bar");
        SetInfo(menu, "Carta del Hoyo 19", "Café ................. 1,50 €\nCaña .................. 2,50 €\nRefresco ............ 2,20 €\nBocadillo de lomo ... 4,80 €\nTortilla (pincho) ... 2,80 €\n\nPide a Paco desde la conversación y paga en la caja.\nInvita la casa si haces hoyo en uno.", "leer", "CARTA");
        var chatter = Empty("Ambiente_Bar", root, new Vector3(4f, y + 1.5f, -21f));
        chatter.AddComponent<AudioSource>().playOnAwake = false;
        var amb = chatter.AddComponent<AmbientSound>();
        amb.loop = GameAudio.Loop.BarChatter;
        amb.volume = 0.22f;
        amb.minDistance = 2f;
        amb.maxDistance = 13f;

        // Setos y carritos aparcados
        foreach (float x in new[] { -8f, -6f, -4f, 4f, 6f, 8f }) Place("Seto_2m", tCampo, new Vector3(x, 0f, -31.2f));
        Place("Carrito_Golf", tCampo, new Vector3(-12.5f, 0f, -26f), 0f);
        Place("Carrito_Golf", tCampo, new Vector3(-14.5f, 0f, -26.4f), 8f);
    }

    static void Cabin()
    {
        var b = CourseLayout.Cabin();
        Transform root = BuildBuilding(b);
        float y = b.origin.y;
        var mob = Empty("Mobiliario", root, Vector3.zero).transform;

        Rect tr = CourseLayout.CabinTerrace;
        for (float x = tr.xMin + 1f; x < tr.xMax; x += 2f) Place("Tarima_2x2", root, new Vector3(x, y, 16f));
        Box("Zocalo_Terraza", root, new Vector3(tr.center.x, (y - 0.2f - 0.8f) / 2f, 16f), new Vector3(tr.width, y - 0.2f + 0.8f, 2f), "Piedra");
        foreach (float x in new[] { -14f, -10f })
        {
            Place("Mesa", mob, OnGround(x, 13.6f));
            Place("Sombrilla", mob, OnGround(x, 13.6f));
            Place("Silla", mob, OnGround(x - 0.8f, 13.6f), 90f);
            Place("Silla", mob, OnGround(x + 0.8f, 13.6f), -90f);
        }

        foreach (float x in new[] { -13f, -11f }) Place("Barra_Bar_2m", mob, new Vector3(x, y, 21.3f), 0f);
        var marta = Place("NPC_Camarera", tInteraccion, new Vector3(-12f, y, 22.3f), 180f, "Marta_Cabana");
        var md = marta.GetComponent<NpcDialogue>();
        md.npcName = "Marta (La Cabaña)";
        var lemon = Place("Nevera_Refrescos_Limon", tInteraccion, new Vector3(-10.6f, y + 1.1f, 21.3f), 0f);
        // Agua: dispensador "escondido" (sin collider, no se ve): solo lo usa Marta al servir
        var waterStock = Empty("Almacen_Agua", root, new Vector3(-12.8f, y + 0.4f, 22.6f));
        var water = waterStock.AddComponent<ItemDispenser>();
        water.itemPrefab = P["Botella_Agua"].GetComponent<Grabbable>();
        water.poolSize = 4;
        water.actionText = "agua";
        var serveC = Empty("Punto_Servir", root, new Vector3(-12.4f, y + 1.11f, 21.0f));
        md.greetings = new[]
        {
            "¡Hola! Bienvenido a La Cabaña. Aquí para todo el mundo entre el hoyo 1 y el 2.",
            "¡Buenas! ¿Un descanso antes del lago?",
        };
        md.topics = new[]
        {
            new NpcDialogue.DialogueTopic { question = "¿Cómo se juega el hoyo 2?", answers = new[] { "El 2 es el del lago. Apunta un poco a la derecha de la fuente y no te pases de fuerza: el green es pequeño.", "Si te da miedo el agua, el puente de madera es un buen atajo para ir andando hasta el green." } },
            new NpcDialogue.DialogueTopic { question = "¿Cuánto llevas aquí?", answers = new[] { "Doce veranos. La Cabaña la montó mi padre con madera de las encinas que se cayeron en una tormenta.", "Desde que abrimos. Me sé el nombre de todos los socios... y sus excusas." } },
            new NpcDialogue.DialogueTopic { question = "¿Y si se va la luz?", answers = new[] { "El interruptor está junto a la puerta del este. Aquí se va la luz cada vez que Paco enchufa la cafetera." } },
        };
        md.drinks = new[]
        {
            new NpcDialogue.DrinkOrder { label = "Un refresco de limón", source = lemon.GetComponent<ItemDispenser>(), price = 2f, line = "Limón bien frío, como siempre." },
            new NpcDialogue.DrinkOrder { label = "Una botella de agua", source = water, price = 1.2f, line = "Agüita, que con este sol hace falta." },
        };
        md.serveSpot = serveC.transform;
        md.farewells = new[] { "¡Suerte con el lago!", "¡Hasta luego!" };
        md.danceLines = new[] { "¡Eso está hecho! Aquí en La Cabaña bailamos todos los viernes." };
        marta.GetComponent<NpcAnimator>().displayName = "Marta";
        Record(marta);
        Place("Papelera", tInteraccion, new Vector3(-15.45f, y, 17.6f), 0f, "Papelera_Cabana");
        foreach (float x in new[] { -13.5f, -12f, -10.5f }) Place("Taburete", mob, new Vector3(x, y, 20.3f));
        Place("Mesa", mob, new Vector3(-14.6f, y, 18.2f));
        Place("Taburete", mob, new Vector3(-14.6f, y, 17.5f));
        var lamp = Place("Lampara_Techo", mob, new Vector3(-12f, y + 2.8f, 19.5f));
        var sw = Place("Interruptor", tInteraccion, new Vector3(-8.12f, y + 1.25f, 18.4f), 90f, "Interruptor_Cabana");
        ConfigureSwitch(sw, "la luz de La Cabaña", lamp);
        var menu = Place("Cartel_Info", tInteraccion, OnGround(-8.6f, 14.6f), 0f, "Carta_Cabana");
        SetInfo(menu, "La Cabaña · carta", "Refresco de limón .... 2,00 €\nAgua ..................... 1,20 €\nBocadillo de jamón ... 4,50 €\nHelado .................. 1,80 €\n\nAbierto hasta el atardecer.", "leer", "CARTA");

        // Rótulo sobre la fachada sur
        Box("Rotulo", root, new Vector3(-12f, y + b.wallHeight + 0.75f, 16.95f), new Vector3(3.4f, 0.6f, 0.08f), "MaderaOscura", false);
        WorldText(root, "LA CABAÑA", new Vector3(-12f, y + b.wallHeight + 0.75f, 16.9f), Vector3.zero, new Vector2(3.3f, 0.55f), 40, new Color(1f, 0.9f, 0.6f));
        Place("Carrito_Golf", tCampo, OnGround(-5.5f, 15.5f), 30f);
    }

    static void ConfigureSwitch(GameObject sw, string label, params GameObject[] lamps)
    {
        LightSwitch ls = sw.GetComponent<LightSwitch>();
        ls.label = label;
        var lights = new List<Light>();
        var bulbs = new List<Renderer>();
        foreach (GameObject l in lamps)
        {
            lights.AddRange(l.GetComponentsInChildren<Light>());
            foreach (Renderer r in l.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial == M["LamparaOn"]) bulbs.Add(r);
        }
        ls.lights = lights.ToArray();
        ls.lamps = bulbs.ToArray();
        Record(sw);
    }

    static void SetInfo(GameObject sign, string title, string body, string verb, string boardText = null)
    {
        InfoPoint ip = sign.GetComponent<InfoPoint>();
        ip.title = title;
        ip.body = body;
        ip.verb = verb;
        Text t = sign.GetComponentInChildren<Text>(true);
        if (t != null) t.text = boardText ?? "INFO";
        Record(sign);
    }

    // =====================================================================
    //  Valla, límites y decoración
    // =====================================================================
    static void FenceAndBounds()
    {
        var fence = Empty("Valla", tCampo, Vector3.zero).transform;
        Rect f = CourseLayout.Fence;
        void Run(Vector3 from, Vector3 to, float yaw, float gapMin = 1f, float gapMax = -1f)
        {
            float len = Vector3.Distance(from, to);
            Vector3 dir = (to - from).normalized;
            int count = Mathf.CeilToInt(len / 4f);
            for (int k = 0; k < count; k++)
            {
                float s = Mathf.Min(k * 4f, len - 4f);
                Vector3 p = from + dir * s;
                float along = Vector3.Dot(p + dir * 2f - from, dir);
                if (gapMax > gapMin && along + 2f > gapMin && along - 2f < gapMax) continue;
                Place("Valla_4m", fence, OnGround(p.x, p.z), yaw);
            }
        }
        // Sur (con la entrada en el centro), este, norte y oeste
        float gateFrom = -f.xMin - 4f, gateTo = -f.xMin + 4f;
        Run(new Vector3(f.xMin, 0, f.yMin), new Vector3(f.xMax, 0, f.yMin), 0f, gateFrom, gateTo);
        Run(new Vector3(f.xMax, 0, f.yMin), new Vector3(f.xMax, 0, f.yMax), -90f);
        Run(new Vector3(f.xMax, 0, f.yMax), new Vector3(f.xMin, 0, f.yMax), 180f);
        Run(new Vector3(f.xMin, 0, f.yMax), new Vector3(f.xMin, 0, f.yMin), 90f);

        Place("Arco_Entrada", tCampo, new Vector3(0f, 0f, f.yMin), 0f);
        var welcome = Place("Cartel_Info", tInteraccion, OnGround(4.2f, -33.8f), 200f, "Cartel_Bienvenida");
        SetInfo(welcome, "Club de Golf Valdeencinas", "Pitch & putt de 2 hoyos (par 6) con casa club y el bar La Cabaña.\n\nEmpieza en la Recepción de la casa club (de frente) o ve directo a la salida del Hoyo 1 (tecla 4).\n¿Dónde estás? Arriba a la izquierda. ¿Qué puedes hacer? Mira el centro de la pantalla.\nPulsa H para ver todos los controles.", "leer", "BIENVENIDO");

        // Muros invisibles en el borde del terreno (el jugador no sale del mapa)
        var bounds = Empty("Limites", tCampo, Vector3.zero).transform;
        Vector3 tp = CourseLayout.TerrainPos, ts = CourseLayout.TerrainSize;
        void Wall(Vector3 c, Vector3 size)
        {
            var go = new GameObject("Limite") { layer = Layers.PlayerBlocker };
            go.transform.SetParent(bounds, false);
            go.transform.position = c;
            go.AddComponent<BoxCollider>().size = size;
        }
        Wall(new Vector3(0, 2, tp.z + 1f), new Vector3(ts.x, 12, 1));
        Wall(new Vector3(0, 2, tp.z + ts.z - 1f), new Vector3(ts.x, 12, 1));
        Wall(new Vector3(tp.x + 1f, 2, tp.z + ts.z / 2f), new Vector3(1, 12, ts.z));
        Wall(new Vector3(tp.x + ts.x - 1f, 2, tp.z + ts.z / 2f), new Vector3(1, 12, ts.z));
    }

    static void Decoration()
    {
        var deco = Empty("Decoracion", tCampo, Vector3.zero).transform;
        foreach (var (x, z, yaw) in new[] { (-14f, -12.6f, 180f), (8f, 26.5f, 180f), (19f, -13f, 200f), (-24.5f, 27f, 160f), (38f, -14f, 220f) })
        {
            Place("Banco", deco, OnGround(x, z), yaw);
            Place("Papelera", deco, OnGround(x + 1.3f, z));
        }
        // Camino desde el aparcamiento exterior
        Place("Seto_2m", deco, OnGround(-4.5f, -38.5f), 90f);
        Place("Seto_2m", deco, OnGround(4.5f, -38.5f), 90f);
    }

    // =====================================================================
    //  Árboles (muestreo con rechazo, semilla fija → siempre el mismo bosque)
    // =====================================================================
    static bool FreeForTree(Vector3 p, float clearance)
    {
        Rect f = CourseLayout.Fence;
        if (p.x < f.xMin + 1.2f || p.x > f.xMax - 1.2f || p.z < f.yMin + 1.2f || p.z > f.yMax - 1.2f) return false;
        foreach (var z in zones)
        {
            float extra = z.surface == SurfaceType.Path ? 1.2f : clearance;
            bool inside = z.shape == ZoneShape.Ellipse
                ? SurfaceZone.EllipseNorm(z.a, z.yaw, z.radii.x + extra, z.radii.y + extra, p) <= 1f
                : SurfaceZone.CapsuleDistance(z.a, z.b, p) <= z.radius + extra;
            if (inside) return false;
        }
        foreach (Rect r in new[] { new Rect(-16f, -38f, 32f, 26f), new Rect(-19f, 11f, 14f, 15f), new Rect(6f, -17f, 8f, 5f) })
            if (r.Contains(new Vector2(p.x, p.z))) return false;
        foreach (var hole in CourseLayout.Holes)
            if (SurfaceZone.CapsuleDistance(hole.tee, hole.cup, p) < 4.5f) return false;   // no tapar la línea de juego
        // Corredores visuales: desde la terraza (espacio prospectivo) se tiene que ver la fuente (hito)
        if (SurfaceZone.CapsuleDistance(new Vector3(0, 0, -13f), CourseLayout.LakeCenter, p) < 5f) return false;
        if (SurfaceZone.CapsuleDistance(new Vector3(-12f, 0, 14f), new Vector3(0, 0, 24f), p) < 3f) return false;
        foreach (Vector3 t in trees)
            if ((t - p).sqrMagnitude < 16f) return false;
        return true;
    }

    static void Trees()
    {
        var parent = Empty("Arboles", tCampo, Vector3.zero).transform;
        var rng = new System.Random(2026);
        float R() => (float)rng.NextDouble();

        void Plant(Vector3 p)
        {
            bool pine = p.z > 18f ? R() < 0.6f : R() < 0.25f;
            string[] kinds = pine ? PinePrefabs : OakPrefabs;
            string kind = kinds[Mathf.Min(kinds.Length - 1, (int)(R() * kinds.Length))];
            GameObject tree = Place(kind, parent, OnGround(p.x, p.z) - Vector3.up * 0.08f, R() * 360f);
            float s = 0.8f + R() * 0.45f;
            tree.transform.localScale = new Vector3(s, s * (0.9f + R() * 0.2f), s);
            Record(tree);
            trees.Add(p);
        }

        // Anillo perimetral
        Rect f = CourseLayout.Fence;
        for (float x = f.xMin + 3f; x <= f.xMax - 3f; x += 5.5f)
            foreach (float z in new[] { f.yMin + 2.8f, f.yMax - 2.8f })
            {
                var p = new Vector3(x + (R() - 0.5f) * 2f, 0, z + (R() - 0.5f) * 1.2f);
                if (FreeForTree(p, 2.5f)) Plant(p);
            }
        for (float z = f.yMin + 3f; z <= f.yMax - 3f; z += 5.5f)
            foreach (float x in new[] { f.xMin + 2.8f, f.xMax - 2.8f })
            {
                var p = new Vector3(x + (R() - 0.5f) * 1.2f, 0, z + (R() - 0.5f) * 2f);
                if (FreeForTree(p, 2.5f)) Plant(p);
            }
        // Encinar entre los hoyos y bosquetes
        for (int k = 0; k < 900 && trees.Count < 95; k++)
        {
            var p = new Vector3(Mathf.Lerp(f.xMin, f.xMax, R()), 0, Mathf.Lerp(f.yMin, f.yMax, R()));
            if (FreeForTree(p, 3f)) Plant(p);
        }
    }

    // =====================================================================
    //  Zonas con nombre exteriores
    // =====================================================================
    static NamedArea Area(string name, string group, Vector3 center, Vector3 size, bool outdoor, float yaw = 0f)
    {
        var go = Empty("Zona_" + name, tZonas, center, yaw);
        NamedArea a = go.AddComponent<NamedArea>();
        a.areaName = name;
        a.group = group;
        a.size = size;
        a.outdoor = outdoor;
        return a;
    }

    static void Areas()
    {
        Area("Campo", "", new Vector3(0, 2, -3), new Vector3(110, 30, 90), true);
        Area("Entrada", "Club de Golf Valdeencinas", new Vector3(0, 1, -37), new Vector3(16, 8, 10), true);
        Area("Explanada de la casa club", "", new Vector3(0, 1, -24), new Vector3(36, 8, 26), true);
        Area("Terraza", "Casa club", new Vector3(0, 1.5f, -16), new Vector3(16, 5, 4.4f), true);
        Area("Putting green", "Zona de prácticas", new Vector3(26, 1, -24), new Vector3(24, 8, 16), true);
        Area("Hoyo 1 · El Encinar", "Par 3", new Vector3(-31, 2, 5), new Vector3(26, 12, 52), true);
        Area("Encinar", "Entre los hoyos", new Vector3(-11, 2, 0), new Vector3(18, 12, 22), true);
        Area("Hoyo 2 · La Fuente", "Par 3", new Vector3(22, 2, 9), new Vector3(44, 12, 40), true);
        Area("Lago de la Fuente", "Hoyo 2", CourseLayout.LakeCenter, new Vector3(13, 8, 19), true, CourseLayout.LakeYaw);
        Vector3 a = CourseLayout.BridgeA, b = CourseLayout.BridgeB;
        Area("Puente de los Socios", "Atajo sobre el lago", (a + b) * 0.5f + Vector3.up, new Vector3(3, 6, 14), true, CourseLayout.YawTo(a, b));
        Area("Terraza de La Cabaña", "La Cabaña", new Vector3(-12, 1.5f, 14.6f), new Vector3(10, 5, 5), true);
    }

    // =====================================================================
    //  Sistemas de juego, jugador, interfaz
    // =====================================================================
    static void GameSystems(HoleData[] holes)
    {
        // Jugador
        var start = CourseLayout.Travel[0];
        GameObject player = Place("Jugador", null, start.pos, start.yaw);

        // Bola del jugador, marcador y salpicadura
        GameObject ball = Place("Bola_Golf", tJuego, holes[0].tee.position + Vector3.up * 0.2f, 0f, "Bola_Jugador");
        GameObject marker = Place("Marcador_Bola", tJuego, ball.transform.position + Vector3.up * 2f);
        var splashGo = Empty("Salpicadura", tJuego, CourseLayout.LakeCenter);
        splashGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem splash = Burst(splashGo, new Color(0.85f, 0.95f, 1f), new Color(0.55f, 0.75f, 0.9f), 40, 0.9f, 3f, 6f, 0.06f, 0.14f, 1.2f, 20f);
        GolfBall gb = ball.GetComponent<GolfBall>();
        gb.marker = marker.transform;
        gb.splashParticles = splash;
        Record(ball);

        var gc = Empty("GameController", null, Vector3.zero);
        GolfManager gm = gc.AddComponent<GolfManager>();
        gm.holes = new HoleDefinition[holes.Length];
        for (int i = 0; i < holes.Length; i++) gm.holes[i] = holes[i].def;
        gm.playerBall = gb;
        gm.bounds = CourseLayout.Fence;
        gm.waterLevel = CourseLayout.WaterLevel;

        // Viaje rápido
        QuickTravel qt = gc.AddComponent<QuickTravel>();
        var pts = Empty("PuntosViaje", gc.transform, Vector3.zero).transform;
        qt.points = new QuickTravel.TravelPoint[CourseLayout.Travel.Length];
        for (int i = 0; i < CourseLayout.Travel.Length; i++)
        {
            var t = CourseLayout.Travel[i];
            Vector3 p = t.pos;
            if (p.y <= 0.01f) p.y = Ground(p);
            var go = Empty($"{i + 1}_{t.name}", pts, p, t.yaw);
            qt.points[i] = new QuickTravel.TravelPoint { name = t.name, point = go.transform };
        }
        player.transform.position = qt.points[0].point.position;

        // Sonido ambiente general (pájaros, no espacial)
        var birds = Empty("Ambiente_Pajaros", gc.transform, Vector3.zero);
        birds.AddComponent<AudioSource>().playOnAwake = false;
        var amb = birds.AddComponent<AmbientSound>();
        amb.loop = GameAudio.Loop.Birds;
        amb.spatial = false;
        amb.volume = 0.22f;

        // Cámara del minimapa (cenital, ortográfica, sin tejados)
        var mapGo = new GameObject("CamaraMinimapa");
        mapGo.transform.SetPositionAndRotation(new Vector3(CourseLayout.Fence.center.x, 60f, CourseLayout.Fence.center.y), Quaternion.Euler(90f, 0f, 0f));
        Camera mc = mapGo.AddComponent<Camera>();
        mc.orthographic = true;
        mc.orthographicSize = CourseLayout.Fence.height / 2f + 0.8f;
        mc.aspect = 4f / 3f;
        mc.cullingMask = ~((1 << Layers.Roof) | (1 << Layers.Ball) | (1 << Layers.Player));
        mc.clearFlags = CameraClearFlags.SolidColor;
        mc.backgroundColor = new Color(0.2f, 0.33f, 0.18f);
        mc.nearClipPlane = 1f;
        mc.farClipPlane = 120f;
        mc.enabled = false;

        // Interfaz
        var hudGo = new GameObject("HUD");
        HUD hud = hudGo.AddComponent<HUD>();
        hud.mapCamera = mc;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        // Marcadores del minimapa para los edificios
        foreach (var (pos, color) in new[] { (new Vector3(0, 0, -24), new Color(0.95f, 0.9f, 0.7f)), (new Vector3(-12, 0, 20), new Color(0.75f, 0.5f, 0.3f)) })
        {
            var mm = Empty("MarcaMapa", tZonas, pos);
            MapMarker m = mm.AddComponent<MapMarker>();
            m.color = color;
            m.size = 14f;
        }
    }

    static void MapLabels()
    {
        var parent = Empty("EtiquetasMapa", null, Vector3.zero).transform;
        foreach (var (text, x, z, size) in new[]
        {
            ("CASA CLUB", 0f, -24f, 160), ("HOYO 1", -36f, 0f, 170), ("HOYO 2", 28f, 10f, 170), ("LA CABAÑA", -12f, 26.5f, 140),
            ("PUTTING", 26f, -31f, 130), ("ENTRADA", 9f, -34.5f, 120), ("TERRAZA", 0f, -12.3f, 110), ("LAGO", 16f, 12f, 120), ("ENCINAR", -11f, -2f, 120)
        })
        {
            Text t = WorldText(parent, text, new Vector3(x, 15f, z), new Vector3(90f, 0f, 0f), new Vector2(24f, 4f), size, Color.white);
            Outline o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(6f, -6f);
        }
        SetLayerRecursive(parent.gameObject, Layers.MapOnly);
    }
}
