using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kit modular de prefabs, todos hechos con primitivas de Unity sobre un módulo de 2 x 2 m.
/// Convención: el pivote de paredes y suelos está en el centro de la base del módulo y las paredes
/// se extienden a lo largo de su eje X local (2 m), con 0,2 m de grosor en Z.
/// </summary>
public static partial class GolfCourseBuilder
{
    const float WallT = 0.2f;

    static void CreatePrefabs()
    {
        // ---------------- Arquitectura ----------------
        Floor("Suelo_Baldosa_2x2", "Baldosa");
        Floor("Suelo_Madera_2x2", "MaderaSuelo");
        Floor("Tarima_2x2", "Tarima");
        foreach (bool wood in new[] { false, true })
        {
            string mat = wood ? "MaderaPared" : "Yeso";
            string sfx = wood ? "_Madera" : "";
            float h = wood ? 2.8f : 3f;
            Wall("Pared" + sfx + "_2m", mat, h);
            WindowWall("Pared" + sfx + "_Ventana_2m", mat, h);
            DoorWall("Pared" + sfx + "_Puerta_2m", mat, h, wood);
            ArchWall("Pared" + sfx + "_Hueco_2m", mat, h);
            Pillar("Pilar" + sfx + "_Esquina", wood ? "MaderaOscura" : "Piedra", h);
        }
        Roof("Techo_2x2", "Teja");
        Roof("Techo_Madera_2x2", "TejaCabana");
        Stairs();
        Ramp();

        // ---------------- Mobiliario ----------------
        Table();
        Stool();
        Chair();
        Counter("Barra_Bar_2m", "MaderaOscura", "Marmol");
        Counter("Mostrador_2m", "Yeso", "MaderaOscura");
        Shelf();
        Locker();
        Bench("Banco", "MaderaOscura");
        Parasol();
        CeilingLamp();
        LightSwitchPrefab();
        JukeboxPrefab();
        Plant();
        Desk();
        Computer();

        // ---------------- Juego (antes que los que los usan) ----------------
        Ball("Bola_Golf", false);
        Ball("Bola_Practica", true);
        BallMarker();
        Club();
        Can("Refresco_Cola", "Lata", "refresco de cola");
        Can("Refresco_Limon", "LataLimon", "refresco de limón");
        DrinkPrefabs();
        Trophy();
        Towel();
        Player();
        CreateCharacters();

        BallBasket();
        DrinksCooler();
        CafeProps();

        // ---------------- Campo ----------------
        ProceduralTrees();
        Hedge();
        TeeBoxPrefab();
        Flag("Bandera_Hoyo", false);
        Flag("Bandera_Practica", true);
        Fence();
        InfoSign();
        FlagPole();
        Fountain();
        Bridge();
        LakePrefab();
        Bin();
        GolfCart();
        EntranceArch();
    }

    // =====================================================================
    //  Arquitectura
    // =====================================================================
    static void Floor(string name, string mat)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Losa", root.transform, new Vector3(0, -0.1f, 0), new Vector3(2f, 0.2f, 2f), mat);
        SavePrefab(root, "Arquitectura");
    }

    static void Wall(string name, string mat, float h)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Muro", root.transform, new Vector3(0, h / 2f, 0), new Vector3(2f, h, WallT), mat);
        SavePrefab(root, "Arquitectura");
    }

    static void WindowWall(string name, string mat, float h)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Antepecho", root.transform, new Vector3(0, 0.45f, 0), new Vector3(2f, 0.9f, WallT), mat);
        Box("Dintel", root.transform, new Vector3(0, (2.4f + h) / 2f, 0), new Vector3(2f, h - 2.4f, WallT), mat);
        Box("Vidrio", root.transform, new Vector3(0, 1.65f, 0), new Vector3(1.9f, 1.5f, 0.03f), "Vidrio");
        Box("Parteluz", root.transform, new Vector3(0, 1.65f, 0), new Vector3(0.06f, 1.5f, 0.12f), "Blanco", false);
        Box("Alfeizar", root.transform, new Vector3(0, 0.92f, 0), new Vector3(2f, 0.05f, 0.3f), "Blanco", false);
        SavePrefab(root, "Arquitectura");
    }

    static void DoorWall(string name, string mat, float h, bool wood)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Jamba_I", root.transform, new Vector3(-0.925f, 1.1f, 0), new Vector3(0.15f, 2.2f, WallT), mat);
        Box("Jamba_D", root.transform, new Vector3(0.925f, 1.1f, 0), new Vector3(0.15f, 2.2f, WallT), mat);
        Box("Dintel", root.transform, new Vector3(0, (2.2f + h) / 2f, 0), new Vector3(2f, h - 2.2f, WallT), mat);
        var hinge = Empty("Bisagra", root.transform, new Vector3(-0.85f, 0f, 0f));
        Box("Hoja", hinge.transform, new Vector3(0.85f, 1.1f, 0f), new Vector3(1.68f, 2.18f, 0.06f), wood ? "MaderaOscura" : "MaderaSuelo");
        Prim(PrimitiveType.Sphere, "Pomo_A", hinge.transform, new Vector3(1.5f, 1.0f, 0.06f), Vector3.one * 0.07f, "Metal", false);
        Prim(PrimitiveType.Sphere, "Pomo_B", hinge.transform, new Vector3(1.5f, 1.0f, -0.06f), Vector3.one * 0.07f, "Metal", false);
        Door d = root.AddComponent<Door>();
        d.hinge = hinge.transform;
        d.label = "puerta";
        SavePrefab(root, "Arquitectura");
    }

    static void ArchWall(string name, string mat, float h)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Dintel", root.transform, new Vector3(0, (2.4f + h) / 2f, 0), new Vector3(2f, h - 2.4f, WallT), mat);
        Box("Jamba_I", root.transform, new Vector3(-0.95f, 1.2f, 0), new Vector3(0.1f, 2.4f, WallT), mat);
        Box("Jamba_D", root.transform, new Vector3(0.95f, 1.2f, 0), new Vector3(0.1f, 2.4f, WallT), mat);
        SavePrefab(root, "Arquitectura");
    }

    static void Pillar(string name, string mat, float h)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Pilar", root.transform, new Vector3(0, (h + 0.25f) / 2f, 0), new Vector3(0.34f, h + 0.25f, 0.34f), mat);
        SavePrefab(root, "Arquitectura");
    }

    static void Roof(string name, string mat)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Losa", root.transform, new Vector3(0, 0.1f, 0), new Vector3(2f, 0.2f, 2f), mat);
        Box("Falso_Techo", root.transform, new Vector3(0, -0.01f, 0), new Vector3(2f, 0.02f, 2f), mat == "Teja" ? "Yeso" : "MaderaSuelo", false);
        SetLayerRecursive(root, Layers.Roof);
        SavePrefab(root, "Arquitectura");
    }

    /// <summary>Tres peldaños de 0,15 m (salvan 0,45 m). Suben hacia +Z; el pivote es el borde superior.</summary>
    static void Stairs()
    {
        var root = Empty("Escalones_2m", null, Vector3.zero);
        for (int k = 0; k < 3; k++)
        {
            float top = 0.15f * (k + 1);
            float zc = -0.15f - 0.3f * (2 - k);
            Box("Peldano_" + k, root.transform, new Vector3(0, top / 2f, zc), new Vector3(2f, top, 0.3f), "PiedraClara");
        }
        SavePrefab(root, "Arquitectura");
    }

    /// <summary>Rampa accesible de 3,2 m (pendiente ~8 %) que sube 0,45 m hacia +Z.</summary>
    static void Ramp()
    {
        var root = Empty("Rampa_2m", null, Vector3.zero);
        float len = 3.2f, rise = 0.45f;
        float ang = Mathf.Atan2(rise, len) * Mathf.Rad2Deg;
        Box("Plano", root.transform, new Vector3(0, rise / 2f - 0.05f, -len / 2f), new Vector3(2f, 0.1f, Mathf.Sqrt(len * len + rise * rise)), "PiedraClara", true, new Vector3(-ang, 0, 0));
        Box("Murete_I", root.transform, new Vector3(-1.05f, 0.35f, -len / 2f), new Vector3(0.1f, 0.7f, len), "Piedra");
        Box("Murete_D", root.transform, new Vector3(1.05f, 0.35f, -len / 2f), new Vector3(0.1f, 0.7f, len), "Piedra");
        SavePrefab(root, "Arquitectura");
    }

    // =====================================================================
    //  Mobiliario
    // =====================================================================
    static void Table()
    {
        var root = Empty("Mesa", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Tablero", root.transform, new Vector3(0, 0.75f, 0), new Vector3(1f, 0.02f, 1f), "MaderaSuelo");
        Prim(PrimitiveType.Cylinder, "Pie", root.transform, new Vector3(0, 0.37f, 0), new Vector3(0.08f, 0.37f, 0.08f), "Metal", false);
        Prim(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0, 0.02f, 0), new Vector3(0.5f, 0.02f, 0.5f), "Metal", false);
        SavePrefab(root, "Mobiliario");
    }

    static void Stool()
    {
        var root = Empty("Taburete", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Asiento", root.transform, new Vector3(0, 0.745f, 0), new Vector3(0.38f, 0.035f, 0.38f), "Cuero");
        Prim(PrimitiveType.Cylinder, "Base_Asiento", root.transform, new Vector3(0, 0.7f, 0), new Vector3(0.3f, 0.012f, 0.3f), "Cromo", false);
        Prim(PrimitiveType.Cylinder, "Pata", root.transform, new Vector3(0, 0.36f, 0), new Vector3(0.05f, 0.34f, 0.05f), "Cromo", false);
        Prim(PrimitiveType.Cylinder, "Aro", root.transform, new Vector3(0, 0.28f, 0), new Vector3(0.32f, 0.008f, 0.32f), "Cromo", false);
        Prim(PrimitiveType.Cylinder, "Pie", root.transform, new Vector3(0, 0.008f, 0), new Vector3(0.38f, 0.008f, 0.38f), "Cromo", false);
        AddSeat(root, new Vector3(0, 0.78f, 0), 0f, "el taburete");
        SavePrefab(root, "Mobiliario");
    }

    static void Chair()
    {
        var root = Empty("Silla", null, Vector3.zero);
        Box("Asiento", root.transform, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 0.45f), "MaderaSuelo");
        Box("Cojin", root.transform, new Vector3(0, 0.485f, 0.01f), new Vector3(0.4f, 0.025f, 0.4f), "Cuero", false);
        Box("Respaldo", root.transform, new Vector3(0, 0.75f, -0.2f), new Vector3(0.45f, 0.55f, 0.05f), "MaderaSuelo");
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0 ? -1 : 1) * 0.19f, z = (i < 2 ? -1 : 1) * 0.19f;
            Box("Pata_" + i, root.transform, new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.44f, 0.04f), "MaderaOscura", false);
        }
        AddSeat(root, new Vector3(0, 0.5f, 0.02f), 0f, "la silla");
        SavePrefab(root, "Mobiliario");
    }

    static void Counter(string name, string body, string top)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Frente", root.transform, new Vector3(0, 0.52f, 0), new Vector3(2f, 1.04f, 0.6f), body);
        Box("Encimera", root.transform, new Vector3(0, 1.07f, 0.02f), new Vector3(2.04f, 0.06f, 0.72f), top);
        SavePrefab(root, "Mobiliario");
    }

    static void Shelf()
    {
        var root = Empty("Estanteria", null, Vector3.zero);
        Box("Lateral_I", root.transform, new Vector3(-0.9f, 1f, 0), new Vector3(0.04f, 2f, 0.4f), "MaderaOscura");
        Box("Lateral_D", root.transform, new Vector3(0.9f, 1f, 0), new Vector3(0.04f, 2f, 0.4f), "MaderaOscura");
        Box("Fondo", root.transform, new Vector3(0, 1f, 0.19f), new Vector3(1.8f, 2f, 0.02f), "MaderaSuelo");
        for (int i = 0; i < 4; i++)
            Box("Balda_" + i, root.transform, new Vector3(0, 0.1f + i * 0.6f, 0), new Vector3(1.8f, 0.03f, 0.4f), "MaderaOscura");
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Taquilla hueca con puerta (reutiliza el script Door). El frente mira a -Z.</summary>
    static void Locker()
    {
        var root = Empty("Taquilla", null, Vector3.zero);
        float w = 0.6f, h = 1.9f, d = 0.5f;
        Box("Fondo", root.transform, new Vector3(0, h / 2f, d / 2f), new Vector3(w, h, 0.02f), "Taquilla");
        Box("Lado_I", root.transform, new Vector3(-w / 2f, h / 2f, 0), new Vector3(0.02f, h, d), "Taquilla");
        Box("Lado_D", root.transform, new Vector3(w / 2f, h / 2f, 0), new Vector3(0.02f, h, d), "Taquilla");
        Box("Techo", root.transform, new Vector3(0, h, 0), new Vector3(w, 0.02f, d), "Taquilla");
        Box("Base", root.transform, new Vector3(0, 0.05f, 0), new Vector3(w, 0.1f, d), "Taquilla");
        Box("Balda", root.transform, new Vector3(0, 1.45f, 0), new Vector3(w, 0.02f, d), "Taquilla", false);
        var hinge = Empty("Bisagra", root.transform, new Vector3(-w / 2f, 0f, -d / 2f));
        Box("Puerta", hinge.transform, new Vector3(w / 2f, h / 2f + 0.02f, -0.015f), new Vector3(w - 0.02f, h - 0.1f, 0.03f), "Taquilla");
        Box("Rejilla", hinge.transform, new Vector3(w / 2f, h - 0.3f, -0.035f), new Vector3(0.35f, 0.12f, 0.01f), "Negro", false);
        Prim(PrimitiveType.Cylinder, "Tirador", hinge.transform, new Vector3(w - 0.08f, 1.0f, -0.04f), new Vector3(0.03f, 0.08f, 0.03f), "Metal", false);
        Door door = root.AddComponent<Door>();
        door.hinge = hinge.transform;
        door.label = "taquilla";
        door.openAngle = 105f;
        SavePrefab(root, "Mobiliario");
    }

    static void Bench(string name, string mat)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Asiento", root.transform, new Vector3(0, 0.45f, 0), new Vector3(1.6f, 0.06f, 0.42f), mat);
        Box("Respaldo", root.transform, new Vector3(0, 0.78f, 0.2f), new Vector3(1.6f, 0.3f, 0.05f), mat);
        Box("Pata_I", root.transform, new Vector3(-0.7f, 0.22f, 0), new Vector3(0.06f, 0.44f, 0.4f), "Metal", false);
        Box("Pata_D", root.transform, new Vector3(0.7f, 0.22f, 0), new Vector3(0.06f, 0.44f, 0.4f), "Metal", false);
        Seat seat = AddSeat(root, new Vector3(0, 0.49f, -0.02f), 180f, "el banco");
        seat.standPoint = Empty("Punto_Levantarse", root.transform, new Vector3(0, 0f, -0.75f)).transform;
        SavePrefab(root, "Mobiliario");
    }

    static void Parasol()
    {
        var root = Empty("Sombrilla", null, Vector3.zero);
        var mast = Prim(PrimitiveType.Cylinder, "Mastil", root.transform, new Vector3(0, 1.2f, 0), new Vector3(0.05f, 1.2f, 0.05f), "Blanco");
        mast.GetComponent<CapsuleCollider>().radius = 2.4f;   // más fácil de apuntar (0,12 m reales)
        var canopy = Empty("Lona", root.transform, new Vector3(0, 2.32f, 0));
        MeshPart("Tela", canopy.transform, Vector3.zero, CanopyMesh(), "TelaCrema");
        Prim(PrimitiveType.Sphere, "Remate", canopy.transform, new Vector3(0, 0.14f, 0), Vector3.one * 0.08f, "MaderaOscura", false);
        for (int i = 0; i < 8; i++)
            Prim(PrimitiveType.Cylinder, "Varilla_" + i, canopy.transform, Quaternion.Euler(0, i * 45f + 22.5f, 0) * new Vector3(0, -0.07f, 0.65f), new Vector3(0.012f, 0.68f, 0.012f), "Metal", false,
                new Vector3(105f, i * 45f + 22.5f, 0));
        ParasolToggle pt = root.AddComponent<ParasolToggle>();
        pt.canopy = canopy.transform;
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Lámpara de techo: el pivote va en el techo; la luz cuelga 0,75 m.</summary>
    static void CeilingLamp()
    {
        var root = Empty("Lampara_Techo", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Cable", root.transform, new Vector3(0, -0.2f, 0), new Vector3(0.02f, 0.2f, 0.02f), "Negro", false);
        Prim(PrimitiveType.Sphere, "Bombilla", root.transform, new Vector3(0, -0.55f, 0), Vector3.one * 0.32f, "LamparaOn", false);
        var lightGo = Empty("Luz", root.transform, new Vector3(0, -0.8f, 0));
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 7.5f;
        l.intensity = 1.4f;
        l.color = new Color(1f, 0.87f, 0.68f);
        l.shadows = LightShadows.None;
        SavePrefab(root, "Mobiliario");
    }

    static void LightSwitchPrefab()
    {
        var root = Empty("Interruptor", null, Vector3.zero);
        Box("Placa", root.transform, new Vector3(0, 0, 0), new Vector3(0.12f, 0.18f, 0.02f), "Blanco", false);
        var lever = Empty("Palanca", root.transform, new Vector3(0, 0, -0.015f));
        Box("Tecla", lever.transform, new Vector3(0, 0, -0.01f), new Vector3(0.05f, 0.08f, 0.02f), "BlancoBrillo", false);
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.35f, 0.4f, 0.12f);
        LightSwitch ls = root.AddComponent<LightSwitch>();
        ls.lever = lever.transform;
        ls.onMaterial = M["LamparaOn"];
        ls.offMaterial = M["LamparaOff"];
        ls.lights = new Light[0];
        ls.lamps = new Renderer[0];
        SavePrefab(root, "Mobiliario");
    }

    static void JukeboxPrefab()
    {
        var root = Empty("Gramola", null, Vector3.zero);
        Box("Cuerpo", root.transform, new Vector3(0, 0.7f, 0), new Vector3(0.9f, 1.4f, 0.55f), "Gramola");
        Prim(PrimitiveType.Cylinder, "Cupula", root.transform, new Vector3(0, 1.4f, 0), new Vector3(0.9f, 0.27f, 0.9f), "Gramola", false, new Vector3(90, 0, 0));
        var speaker = Box("Altavoz", root.transform, new Vector3(0, 0.45f, -0.28f), new Vector3(0.6f, 0.45f, 0.03f), "Negro", false);
        Box("Neon", root.transform, new Vector3(0, 1.05f, -0.28f), new Vector3(0.7f, 0.25f, 0.03f), "Neon", false);
        root.AddComponent<AudioSource>().playOnAwake = false;
        Jukebox j = root.AddComponent<Jukebox>();
        j.speaker = speaker.transform;
        SavePrefab(root, "Mobiliario");
    }

    static void Plant()
    {
        var root = Empty("Maceta", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Tiesto", root.transform, new Vector3(0, 0.25f, 0), new Vector3(0.45f, 0.25f, 0.45f), "Terracota");
        Prim(PrimitiveType.Sphere, "Planta", root.transform, new Vector3(0, 0.75f, 0), new Vector3(0.7f, 0.8f, 0.7f), "Seto", false);
        SavePrefab(root, "Mobiliario");
    }

    static void Desk()
    {
        var root = Empty("Escritorio", null, Vector3.zero);
        Box("Tablero", root.transform, new Vector3(0, 0.74f, 0), new Vector3(1.4f, 0.04f, 0.7f), "MaderaSuelo");
        Box("Cajonera", root.transform, new Vector3(0.45f, 0.36f, 0), new Vector3(0.45f, 0.72f, 0.65f), "MaderaOscura");
        Box("Pata", root.transform, new Vector3(-0.66f, 0.36f, 0), new Vector3(0.05f, 0.72f, 0.65f), "MaderaOscura");
        SavePrefab(root, "Mobiliario");
    }

    static void Computer()
    {
        var root = Empty("Ordenador", null, Vector3.zero);
        Box("Pantalla", root.transform, new Vector3(0, 0.25f, 0), new Vector3(0.55f, 0.34f, 0.04f), "Negro");
        Box("Imagen", root.transform, new Vector3(0, 0.25f, -0.022f), new Vector3(0.5f, 0.29f, 0.005f), "Pantalla", false);
        Box("Pie", root.transform, new Vector3(0, 0.05f, 0.05f), new Vector3(0.06f, 0.1f, 0.06f), "Negro", false);
        Box("Teclado", root.transform, new Vector3(0, 0.01f, -0.25f), new Vector3(0.45f, 0.02f, 0.15f), "Negro", false);
        InfoPoint ip = root.AddComponent<InfoPoint>();
        ip.title = "Ordenador";
        ip.verb = "mirar";
        SavePrefab(root, "Mobiliario");
    }

    // =====================================================================
    //  Juego
    // =====================================================================
    static void Ball(string name, bool practice)
    {
        GameObject root = Prim(PrimitiveType.Sphere, name, null, Vector3.zero, Vector3.one * (GolfBall.Radius * 2f), "BlancoBrillo");
        root.layer = Layers.Ball;
        var mat = new PhysicsMaterial("Bola") { bounciness = 0.45f, dynamicFriction = 0.4f, staticFriction = 0.45f, bounceCombine = PhysicsMaterialCombine.Maximum, frictionCombine = PhysicsMaterialCombine.Average };
        string matPath = $"{ArtRoot}/Materiales/FisicaBola.physicmaterial";
        if (AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(matPath) == null) AssetDatabase.CreateAsset(mat, matPath);
        root.GetComponent<SphereCollider>().sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(matPath);

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.046f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        TrailRenderer tr = root.AddComponent<TrailRenderer>();
        tr.time = 0.6f;
        tr.startWidth = 0.06f;
        tr.endWidth = 0f;
        tr.minVertexDistance = 0.1f;
        tr.sharedMaterial = M["Estela"];
        tr.emitting = false;
        tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
        tr.colorGradient = g;

        GolfBall ball = root.AddComponent<GolfBall>();
        ball.isPractice = practice;
        ball.displayName = practice ? "bola de prácticas" : "tu bola";
        ball.throwSpeed = 7f;

        // Partículas de hierba al golpear
        var fx = Empty("Chispas_Hierba", root.transform, Vector3.zero);
        fx.transform.localScale = Vector3.one / (GolfBall.Radius * 2f);
        ball.hitParticles = Burst(fx, new Color(0.35f, 0.55f, 0.2f), new Color(0.5f, 0.4f, 0.25f), 16, 0.6f, 2f, 4.5f, 0.03f, 0.07f, 1.2f, 35f);
        SavePrefab(root, "Juego");
    }

    static ParticleSystem Burst(GameObject go, Color a, Color b, int count, float life, float speedMin, float speedMax,
        float sizeMin, float sizeMax, float gravity, float coneAngle)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        main.maxParticles = 200;
        var em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = coneAngle;
        sh.radius = 0.05f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = M["Particula"];
        return ps;
    }

    static void BallMarker()
    {
        var root = Empty("Marcador_Bola", null, Vector3.zero);
        Prim(PrimitiveType.Sphere, "Cabeza", root.transform, new Vector3(0, 0.15f, 0), new Vector3(0.3f, 0.3f, 0.3f), "Marcador", false);
        Prim(PrimitiveType.Cylinder, "Punta", root.transform, new Vector3(0, -0.1f, 0), new Vector3(0.08f, 0.15f, 0.08f), "Marcador", false);
        SavePrefab(root, "Juego");
    }

    static void Club()
    {
        var root = Empty("Palo_Golf", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Varilla", root.transform, new Vector3(0, 0, 0), new Vector3(0.025f, 0.45f, 0.025f), "Metal", false);
        Prim(PrimitiveType.Cylinder, "Grip", root.transform, new Vector3(0, 0.36f, 0), new Vector3(0.04f, 0.12f, 0.04f), "Negro", false);
        Box("Cabeza", root.transform, new Vector3(0.04f, -0.46f, 0), new Vector3(0.11f, 0.04f, 0.05f), "Metal", false);
        CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
        cc.radius = 0.04f;
        cc.height = 0.98f;
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.4f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        Grabbable gr = root.AddComponent<Grabbable>();
        gr.displayName = "palo de golf";
        SavePrefab(root, "Juego");
    }

    static void Can(string name, string mat, string display)
    {
        GameObject root = Prim(PrimitiveType.Cylinder, name, null, Vector3.zero, new Vector3(0.066f, 0.06f, 0.066f), mat);
        Object.DestroyImmediate(root.GetComponent<Collider>());
        Prim(PrimitiveType.Cylinder, "Tapa", root.transform, new Vector3(0, 1.01f, 0), new Vector3(0.88f, 0.03f, 0.88f), "Metal", false);
        Box("Anilla", root.transform, new Vector3(0, 1.06f, 0.12f), new Vector3(0.25f, 0.02f, 0.4f), "Metal", false);
        CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
        cc.radius = 0.5f;
        cc.height = 2f;
        Drink(root, display, "lata vacía", 0.35f, null, "¡Qué fresquito!", "Ahhh, cómo entra.", "Burbujas al poder.");
        SavePrefab(root, "Juego");
    }

    static void Trophy()
    {
        var root = Empty("Trofeo", null, Vector3.zero);
        Box("Peana", root.transform, new Vector3(0, 0.04f, 0), new Vector3(0.16f, 0.08f, 0.16f), "MaderaOscura");
        Prim(PrimitiveType.Cylinder, "Pie", root.transform, new Vector3(0, 0.13f, 0), new Vector3(0.03f, 0.05f, 0.03f), "Oro", false);
        Prim(PrimitiveType.Cylinder, "Copa", root.transform, new Vector3(0, 0.24f, 0), new Vector3(0.14f, 0.07f, 0.14f), "Oro");
        Prim(PrimitiveType.Sphere, "Asa_I", root.transform, new Vector3(-0.09f, 0.25f, 0), new Vector3(0.05f, 0.09f, 0.02f), "Oro", false);
        Prim(PrimitiveType.Sphere, "Asa_D", root.transform, new Vector3(0.09f, 0.25f, 0), new Vector3(0.05f, 0.09f, 0.02f), "Oro", false);
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1.2f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        Grabbable gr = root.AddComponent<Grabbable>();
        gr.displayName = "trofeo del club";
        SavePrefab(root, "Juego");
    }

    static void Towel()
    {
        GameObject root = Box("Toalla", null, Vector3.zero, new Vector3(0.35f, 0.08f, 0.25f), "Toalla");
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.4f;
        Grabbable gr = root.AddComponent<Grabbable>();
        gr.displayName = "toalla";
        SavePrefab(root, "Juego");
    }

    static void Player()
    {
        var root = Empty("Jugador", null, Vector3.zero);
        root.tag = "Player";
        CharacterController cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0, 0.9f, 0);
        cc.stepOffset = 0.35f;
        cc.slopeLimit = 50f;
        cc.skinWidth = 0.04f;
        var pivot = Empty("CameraPivot", root.transform, new Vector3(0, 1.65f, 0));
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(pivot.transform, false);
        Camera cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 400f;
        cam.cullingMask = ~(1 << Layers.MapOnly);
        cam.allowHDR = true;
        cam.allowMSAA = true;
        var grading = camGo.AddComponent<Etalonado>();
        grading.shader = Shader.Find("Hidden/GolfClub/Etalonado");
        camGo.AddComponent<AudioListener>();
        var hold = Empty("HoldPoint", camGo.transform, new Vector3(0.05f, -0.15f, 1.0f));

        FirstPersonController fpc = root.AddComponent<FirstPersonController>();
        fpc.cameraPivot = pivot.transform;
        PlayerInteractor pi = root.AddComponent<PlayerInteractor>();
        pi.cam = cam;
        pi.holdPoint = hold.transform;
        SetLayerRecursive(root, Layers.Player);
        SavePrefab(root, "Juego");
    }


    static void BallBasket()
    {
        var root = Empty("Cesta_Bolas", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Cesta", root.transform, new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.2f, 0.5f), "Metal");
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40f * Mathf.Deg2Rad, r = i == 0 ? 0f : 0.15f;
            Prim(PrimitiveType.Sphere, "Bola_" + i, root.transform, new Vector3(Mathf.Cos(a) * r, 0.42f + (i % 3) * 0.02f, Mathf.Sin(a) * r), Vector3.one * 0.1f, "BlancoBrillo", false);
        }
        var spawn = Empty("Salida", root.transform, new Vector3(0, 0.2f, -0.7f));
        BallDispenser d = root.AddComponent<BallDispenser>();
        d.itemPrefab = P["Bola_Practica"].GetComponent<Grabbable>();
        d.spawnPoint = spawn.transform;
        d.poolSize = 8;
        d.actionText = "sacar bola de prácticas";
        SavePrefab(root, "Juego");
    }

    static void DrinksCooler()
    {
        foreach (var (name, can) in new[] { ("Nevera_Refrescos_Cola", "Refresco_Cola"), ("Nevera_Refrescos_Limon", "Refresco_Limon") })
        {
            var root = Empty(name, null, Vector3.zero);
            Box("Caja", root.transform, new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.4f, 0.35f), "Rojo");
            Box("Tapa", root.transform, new Vector3(0, 0.41f, 0), new Vector3(0.52f, 0.03f, 0.37f), "Blanco");
            WorldText(root.transform, "REFRESCOS", new Vector3(0, 0.22f, -0.18f), Vector3.zero, new Vector2(0.45f, 0.12f), 9, Color.white);
            var spawn = Empty("Salida", root.transform, new Vector3(0.45f, 0.15f, -0.1f));
            ItemDispenser d = root.AddComponent<ItemDispenser>();
            d.itemPrefab = P[can].GetComponent<Grabbable>();
            d.spawnPoint = spawn.transform;
            d.poolSize = 5;
            d.actionText = "pedir un refresco";
            SavePrefab(root, "Mobiliario");
        }
    }

    // =====================================================================
    //  Campo
    // =====================================================================
    static void Hedge()
    {
        var root = Empty("Seto_2m", null, Vector3.zero);
        Box("Seto", root.transform, new Vector3(0, 0.45f, 0), new Vector3(2f, 0.9f, 0.7f), "Seto");
        SavePrefab(root, "Campo");
    }

    static void Flag(string name, bool practice)
    {
        var root = Empty(name, null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Borde", root.transform, new Vector3(0, 0.004f, 0), new Vector3(0.26f, 0.003f, 0.26f), "Blanco", false);
        Prim(PrimitiveType.Cylinder, "Agujero", root.transform, new Vector3(0, 0.007f, 0), new Vector3(0.22f, 0.003f, 0.22f), "Negro", false);
        var flag = Empty("Bandera", root.transform, Vector3.zero);
        float h = practice ? 0.9f : 2.2f;
        Prim(PrimitiveType.Cylinder, "Mastil", flag.transform, new Vector3(0, h / 2f, 0), new Vector3(0.025f, h / 2f, 0.025f), "Blanco", false);
        var cloth = Empty("Pano", flag.transform, new Vector3(0, h - 0.2f, 0));
        Box("Tela", cloth.transform, new Vector3(practice ? 0.15f : 0.3f, 0, 0), practice ? new Vector3(0.3f, 0.2f, 0.01f) : new Vector3(0.6f, 0.4f, 0.01f), practice ? "Amarillo" : "Rojo", false);
        cloth.AddComponent<FlagWave>();
        HoleCup cup = root.AddComponent<HoleCup>();
        cup.isPractice = practice;
        cup.flag = flag.transform;
        if (!practice) root.AddComponent<MapMarker>().color = new Color(1f, 0.2f, 0.2f);
        SavePrefab(root, "Campo");
    }

    /// <summary>Tramo de valla de 4 m. Solo frena al jugador (capa PlayerBlocker): las bolas la atraviesan y quedan fuera de límites.</summary>
    static void Fence()
    {
        var root = Empty("Valla_4m", null, Vector3.zero);
        Box("Poste", root.transform, new Vector3(0, 0.55f, 0), new Vector3(0.1f, 1.1f, 0.1f), "Blanco", false);
        Box("Larguero_A", root.transform, new Vector3(2f, 0.45f, 0), new Vector3(4f, 0.08f, 0.04f), "Blanco", false);
        Box("Larguero_B", root.transform, new Vector3(2f, 0.9f, 0), new Vector3(4f, 0.08f, 0.04f), "Blanco", false);
        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(2f, 1.2f, 0);
        bc.size = new Vector3(4f, 2.4f, 0.3f);
        root.layer = Layers.PlayerBlocker;
        SavePrefab(root, "Campo");
    }

    static void FlagPole()
    {
        var root = Empty("Mastil_Club", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0, 0.15f, 0), new Vector3(0.8f, 0.15f, 0.8f), "Piedra");
        Prim(PrimitiveType.Cylinder, "Mastil", root.transform, new Vector3(0, 4.5f, 0), new Vector3(0.1f, 4.5f, 0.1f), "Blanco");
        var cloth = Empty("Pano", root.transform, new Vector3(0, 8.2f, 0));
        Box("Tela", cloth.transform, new Vector3(0.75f, 0, 0), new Vector3(1.5f, 1f, 0.02f), "VerdeClub", false);
        cloth.AddComponent<FlagWave>().amplitude = 18f;
        SavePrefab(root, "Campo");
    }

    /// <summary>Puente de madera de 14 m a lo largo de su Z local (atajo sobre el lago).</summary>
    static void Bridge()
    {
        var root = Empty("Puente_Madera", null, Vector3.zero);
        float len = 14f;
        Box("Tablero", root.transform, new Vector3(0, 0.25f, 0), new Vector3(2f, 0.14f, len), "Tarima");
        for (int s = -1; s <= 1; s += 2)
        {
            Box("Baranda_" + s, root.transform, new Vector3(0.98f * s, 1.05f, 0), new Vector3(0.08f, 0.08f, len), "MaderaOscura");
            for (int i = 0; i <= 7; i++)
                Box($"Poste_{s}_{i}", root.transform, new Vector3(0.98f * s, 0.65f, -len / 2f + i * 2f), new Vector3(0.1f, 0.8f, 0.1f), "MaderaOscura", i == 0 || i == 7);
            for (int i = 1; i < 7; i++)
                Box($"Pilote_{s}_{i}", root.transform, new Vector3(0.9f * s, -0.7f, -len / 2f + i * 2f), new Vector3(0.18f, 1.8f, 0.18f), "MaderaOscura", false);
        }
        SavePrefab(root, "Campo");
    }

    static void LakePrefab()
    {
        GameObject root = Prim(PrimitiveType.Cylinder, "Lago", null, Vector3.zero, new Vector3(2f, 0.005f, 2f), "Agua", false);
        root.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        SavePrefab(root, "Campo");
    }

    static void Bin()
    {
        var root = Empty("Papelera", null, Vector3.zero);
        MeshPart("Cubo", root.transform, Vector3.zero, BinMesh(), "VerdeClub");
        Prim(PrimitiveType.Cylinder, "Aro", root.transform, new Vector3(0, 0.78f, 0), new Vector3(0.44f, 0.012f, 0.44f), "Metal", false);
        Prim(PrimitiveType.Cylinder, "Bolsa", root.transform, new Vector3(0, 0.72f, 0), new Vector3(0.4f, 0.004f, 0.4f), "Negro", false);
        var body = root.AddComponent<BoxCollider>();
        body.center = new Vector3(0, 0.33f, 0);
        body.size = new Vector3(0.38f, 0.66f, 0.38f);
        var mouth = root.AddComponent<BoxCollider>();
        mouth.isTrigger = true;
        mouth.center = new Vector3(0, 0.8f, 0);
        mouth.size = new Vector3(0.46f, 0.3f, 0.46f);
        root.AddComponent<TrashBin>();
        SavePrefab(root, "Campo");
    }

    /// <summary>Carrito de golf conducible: el jugador se sienta en el puesto del conductor (Seat con cart).</summary>
    static void GolfCart()
    {
        var root = Empty("Carrito_Golf", null, Vector3.zero);
        Box("Chasis", root.transform, new Vector3(0, 0.42f, 0), new Vector3(1.2f, 0.25f, 2.3f), "Coche");
        Prim(PrimitiveType.Sphere, "Morro", root.transform, new Vector3(0, 0.56f, 0.82f), new Vector3(1.18f, 0.5f, 0.75f), "Coche", false);
        Box("Suelo", root.transform, new Vector3(0, 0.56f, 0.25f), new Vector3(1.1f, 0.02f, 0.6f), "Negro", false);
        Box("Asiento", root.transform, new Vector3(0, 0.82f, -0.22f), new Vector3(1.08f, 0.14f, 0.52f), "Cuero");
        Box("Base_Asiento", root.transform, new Vector3(0, 0.64f, -0.22f), new Vector3(1.1f, 0.24f, 0.55f), "Coche", false);
        Box("Respaldo", root.transform, new Vector3(0, 1.1f, -0.48f), new Vector3(1.08f, 0.42f, 0.09f), "Cuero");
        Box("Techo", root.transform, new Vector3(0, 2.0f, -0.08f), new Vector3(1.3f, 0.05f, 1.85f), "Coche");
        Box("Parabrisas", root.transform, new Vector3(0, 1.45f, 0.62f), new Vector3(1.15f, 0.7f, 0.015f), "Vidrio", false, new Vector3(-12f, 0, 0));
        foreach (float x in new[] { -0.6f, 0.6f })
            foreach (float z in new[] { -0.9f, 0.68f })
                Box($"Columna_{x}_{z}", root.transform, new Vector3(x, 1.4f, z), new Vector3(0.045f, 1.2f, 0.045f), "Negro", false);
        // Volante
        var wheelPivot = Empty("Volante", root.transform, new Vector3(-0.28f, 1.05f, 0.32f));
        wheelPivot.transform.localRotation = Quaternion.Euler(-55f, 0, 0);
        Prim(PrimitiveType.Cylinder, "Aro", wheelPivot.transform, Vector3.zero, new Vector3(0.32f, 0.012f, 0.32f), "Negro", false);
        Prim(PrimitiveType.Cylinder, "Barra", root.transform, new Vector3(-0.28f, 0.85f, 0.45f), new Vector3(0.04f, 0.22f, 0.04f), "Negro", false, new Vector3(35f, 0, 0));
        // Bolsa de palos detrás
        Box("Soporte_Bolsa", root.transform, new Vector3(0, 0.75f, -1.08f), new Vector3(0.5f, 0.06f, 0.25f), "Negro", false);
        Prim(PrimitiveType.Cylinder, "Bolsa", root.transform, new Vector3(0, 1.1f, -1.05f), new Vector3(0.26f, 0.38f, 0.26f), "VerdeClub", false, new Vector3(-12f, 0, 0));
        for (int i = 0; i < 4; i++)
            Box("Cabeza_" + i, root.transform, new Vector3(-0.07f + (i % 2) * 0.14f, 1.52f, -1.12f + (i / 2) * 0.1f), new Vector3(0.05f, 0.06f, 0.09f), i == 0 ? "Negro" : "Cromo", false);
        // Faros
        foreach (float x in new[] { -0.38f, 0.38f })
            Prim(PrimitiveType.Sphere, "Faro", root.transform, new Vector3(x, 0.62f, 1.18f), new Vector3(0.12f, 0.09f, 0.05f), "LamparaOn", false);
        // Ruedas: pivote (eje X) + neumático y tapacubos
        var wheels = new System.Collections.Generic.List<Transform>();
        foreach (float x in new[] { -0.6f, 0.6f })
            foreach (float z in new[] { -0.75f, 0.75f })
            {
                var w = Empty($"Rueda_{(x < 0 ? "I" : "D")}_{(z < 0 ? "T" : "D")}", root.transform, new Vector3(x, 0.22f, z));
                Prim(PrimitiveType.Cylinder, "Neumatico", w.transform, Vector3.zero, new Vector3(0.44f, 0.09f, 0.44f), "Negro", false, new Vector3(0, 0, 90));
                Prim(PrimitiveType.Cylinder, "Tapacubos", w.transform, new Vector3(x * 0.16f, 0, 0), new Vector3(0.22f, 0.02f, 0.22f), "Cromo", false, new Vector3(0, 0, 90));
                Box("Radio", w.transform, new Vector3(x * 0.17f, 0, 0), new Vector3(0.01f, 0.18f, 0.03f), "Negro", false);
                wheels.Add(w.transform);
            }
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        root.AddComponent<AudioSource>().playOnAwake = false;
        GolfCart cart = root.AddComponent<GolfCart>();
        cart.wheels = wheels.ToArray();
        Seat seat = AddSeat(root, new Vector3(-0.28f, 0.9f, -0.2f), 0f, "el carrito");
        seat.cart = cart;
        seat.standPoint = Empty("Punto_Bajarse", root.transform, new Vector3(-1.25f, 0f, -0.1f)).transform;
        SavePrefab(root, "Campo");
    }

    static void EntranceArch()
    {
        var root = Empty("Arco_Entrada", null, Vector3.zero);
        Box("Pilar_I", root.transform, new Vector3(-3f, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), "Piedra");
        Box("Pilar_D", root.transform, new Vector3(3f, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), "Piedra");
        Box("Viga", root.transform, new Vector3(0, 3.45f, 0), new Vector3(7f, 0.5f, 0.5f), "MaderaOscura");
        Box("Rotulo", root.transform, new Vector3(0, 3.45f, -0.27f), new Vector3(5.6f, 0.42f, 0.04f), "VerdeClub", false);
        WorldText(root.transform, "CLUB DE GOLF VALDEENCINAS", new Vector3(0, 3.45f, -0.3f), Vector3.zero, new Vector2(5.5f, 0.42f), 26, new Color(1f, 0.92f, 0.6f));
        WorldText(root.transform, "BIENVENIDOS", new Vector3(0, 3.45f, 0.27f), new Vector3(0, 180, 0), new Vector2(5.5f, 0.42f), 26, new Color(1f, 0.92f, 0.6f));
        SavePrefab(root, "Campo");
    }
}
