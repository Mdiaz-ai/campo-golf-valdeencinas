using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Props de los bares y objetos interactivos nuevos: bebidas (se cogen y se beben), cafetera y
/// grifo de cerveza (dispensadores con espera), caja registradora, tele, grifos, timbre,
/// botellero, pizarra, cuadros y lámparas colgantes. Todos hechos por nosotros con primitivas
/// y mallas torneadas. Convención para lo que va colgado en la pared: la cara visible mira a -Z.
/// </summary>
public static partial class GolfCourseBuilder
{
    // ---------------------------------------------------------------
    //  Mallas torneadas de vajilla y objetos
    // ---------------------------------------------------------------
    static Mesh GlassMesh() => Lathe("Vaso_Cana", new[] { R(0f, 0f), R(0.002f, 0.03f), R(0.14f, 0.037f), R(0.145f, 0.037f), R(0.142f, 0.034f), R(0.012f, 0.027f), R(0.011f, 0f) }, 18);
    static Mesh CupMesh() => Lathe("Taza", new[] { R(0f, 0f), R(0.002f, 0.024f), R(0.01f, 0.032f), R(0.07f, 0.04f), R(0.075f, 0.04f), R(0.073f, 0.036f), R(0.012f, 0.029f), R(0.011f, 0f) }, 18);
    static Mesh BottleMesh() => Lathe("Botella", new[] { R(0f, 0f), R(0.003f, 0.033f), R(0.17f, 0.034f), R(0.205f, 0.016f), R(0.24f, 0.013f), R(0.242f, 0f) }, 14);
    static Mesh WineBottleMesh() => Lathe("Botella_Vino", new[] { R(0f, 0f), R(0.003f, 0.036f), R(0.2f, 0.037f), R(0.24f, 0.016f), R(0.31f, 0.013f), R(0.312f, 0f) }, 14);
    static Mesh CanopyMesh() => Lathe("Lona_Sombrilla", new[] { R(-0.26f, 1.35f), R(-0.2f, 1.28f), R(0.02f, 0.55f), R(0.13f, 0.06f), R(0.135f, 0f) }, 8, true);
    static Mesh ShadeMesh() => Lathe("Pantalla_Lampara", new[] { R(-0.14f, 0.2f), R(-0.1f, 0.17f), R(0.02f, 0.07f), R(0.05f, 0.03f), R(0.055f, 0f) }, 20, true);
    static Mesh BinMesh() => Lathe("Papelera", new[] { R(0f, 0f), R(0.005f, 0.17f), R(0.75f, 0.21f), R(0.78f, 0.215f) }, 20, true);
    static Mesh BowlMesh() => Lathe("Lavabo", new[] { R(0.0f, 0.06f), R(0.05f, 0.18f), R(0.14f, 0.25f), R(0.16f, 0.26f), R(0.15f, 0.235f), R(0.04f, 0.1f), R(0.03f, 0f) }, 22, true);

    // ---------------------------------------------------------------
    //  Bebidas (Drinkable): hereda de Grabbable, se bebe con F / clic derecho
    // ---------------------------------------------------------------
    static Drinkable Drink(GameObject root, string display, string empty, float mass, Transform liquid, params string[] reactions)
    {
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = mass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        Drinkable d = root.AddComponent<Drinkable>();
        d.displayName = display;
        d.emptyName = empty;
        d.liquid = liquid;
        if (reactions.Length > 0) d.reactions = reactions;
        return d;
    }

    static void DrinkPrefabs()
    {
        // Café en taza con plato
        {
            var root = Empty("Taza_Cafe", null, Vector3.zero);
            Prim(PrimitiveType.Cylinder, "Plato", root.transform, new Vector3(0, 0.004f, 0), new Vector3(0.13f, 0.004f, 0.13f), "Porcelana", false);
            MeshPart("Taza", root.transform, new Vector3(0, 0.008f, 0), CupMesh(), "Porcelana");
            Prim(PrimitiveType.Capsule, "Asa", root.transform, new Vector3(0.047f, 0.05f, 0), new Vector3(0.012f, 0.022f, 0.012f), "Porcelana", false, new Vector3(0, 0, -10f));
            var coffee = Prim(PrimitiveType.Cylinder, "Cafe", root.transform, new Vector3(0, 0.05f, 0), new Vector3(0.066f, 0.03f, 0.066f), "Cafe", false);
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.045f, 0);
            bc.size = new Vector3(0.13f, 0.09f, 0.13f);
            Drink(root, "café", "taza vacía", 0.3f, coffee.transform, "Qué bien sienta un café.", "Fuerte, como a mí me gusta.", "Uf, ¡quema!");
            SavePrefab(root, "Juego");
        }
        // Caña de cerveza (vaso de vidrio, cerveza y espuma)
        {
            var root = Empty("Cana_Cerveza", null, Vector3.zero);
            MeshPart("Vaso", root.transform, Vector3.zero, GlassMesh(), "VidrioClaro");
            var beer = Prim(PrimitiveType.Cylinder, "Cerveza", root.transform, new Vector3(0, 0.064f, 0), new Vector3(0.062f, 0.052f, 0.062f), "Cerveza", false);
            Prim(PrimitiveType.Cylinder, "Espuma", beer.transform, new Vector3(0, 1.12f, 0), new Vector3(1.04f, 0.2f, 1.04f), "Espuma", false);
            var cc = root.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0, 0.073f, 0);
            cc.height = 0.146f;
            cc.radius = 0.038f;
            Drink(root, "caña", "vaso vacío", 0.35f, beer.transform, "¡Bien fresquita!", "Ahhh... justo lo que hacía falta.", "Esto sabe a birdie.");
            SavePrefab(root, "Juego");
        }
        // Botella de agua
        {
            var root = Empty("Botella_Agua", null, Vector3.zero);
            MeshPart("Botella", root.transform, Vector3.zero, BottleMesh(), "VidrioClaro", new Vector3(0.9f, 0.9f, 0.9f));
            var water = Prim(PrimitiveType.Cylinder, "Agua", root.transform, new Vector3(0, 0.075f, 0), new Vector3(0.056f, 0.07f, 0.056f), "AguaBotella", false);
            Prim(PrimitiveType.Cylinder, "Etiqueta", root.transform, new Vector3(0, 0.09f, 0), new Vector3(0.063f, 0.028f, 0.063f), "Etiqueta", false);
            Prim(PrimitiveType.Cylinder, "Tapon", root.transform, new Vector3(0, 0.222f, 0), new Vector3(0.028f, 0.01f, 0.028f), "TapaAzul", false);
            var cc = root.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0, 0.11f, 0);
            cc.height = 0.22f;
            cc.radius = 0.032f;
            Drink(root, "botella de agua", "botella vacía", 0.5f, water.transform, "Agua fresquita. Lo más sano.", "Hidratarse es importante en el campo.");
            SavePrefab(root, "Juego");
        }
    }

    // ---------------------------------------------------------------
    //  Máquinas del bar
    // ---------------------------------------------------------------
    static ParticleSystem Steam(Transform parent, Vector3 pos)
    {
        var go = Empty("Vapor", parent, pos);
        go.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
        ParticleSystem ps = Burst(go, new Color(1f, 1f, 1f, 0.35f), new Color(0.9f, 0.9f, 0.9f, 0.15f), 0, 1.4f, 0.2f, 0.5f, 0.05f, 0.14f, -0.05f, 15f);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        var em = ps.emission;
        em.rateOverTime = 25f;
        em.SetBursts(new ParticleSystem.Burst[0]);
        return ps;
    }

    /// <summary>Cafetera de bar (frente hacia +Z). Prepara el café y deja la taza en la bandeja.</summary>
    static void CoffeeMachine()
    {
        var root = Empty("Cafetera", null, Vector3.zero);
        Box("Cuerpo", root.transform, new Vector3(0, 0.27f, -0.04f), new Vector3(0.56f, 0.36f, 0.4f), "Cromo");
        Box("Base", root.transform, new Vector3(0, 0.045f, -0.02f), new Vector3(0.58f, 0.09f, 0.44f), "Negro");
        Box("Panel", root.transform, new Vector3(0, 0.33f, 0.162f), new Vector3(0.5f, 0.18f, 0.01f), "Rojo", false);
        Box("Calientatazas", root.transform, new Vector3(0, 0.455f, -0.04f), new Vector3(0.52f, 0.01f, 0.36f), "Metal", false);
        for (int i = 0; i < 3; i++)
            MeshPart("Taza_Deco_" + i, root.transform, new Vector3(-0.15f + i * 0.15f, 0.46f, -0.06f), CupMesh(), "Porcelana");
        var drip = Box("Bandeja", root.transform, new Vector3(0, 0.1f, 0.17f), new Vector3(0.42f, 0.02f, 0.16f), "Cromo");
        Prim(PrimitiveType.Cylinder, "Grupo", root.transform, new Vector3(0, 0.215f, 0.19f), new Vector3(0.08f, 0.03f, 0.08f), "Cromo", false);
        Box("Portafiltro", root.transform, new Vector3(0, 0.19f, 0.25f), new Vector3(0.025f, 0.025f, 0.14f), "Negro", false);
        Prim(PrimitiveType.Sphere, "Manometro", root.transform, new Vector3(0.18f, 0.36f, 0.165f), new Vector3(0.07f, 0.07f, 0.02f), "BlancoBrillo", false);
        Prim(PrimitiveType.Sphere, "Piloto", root.transform, new Vector3(-0.2f, 0.36f, 0.168f), Vector3.one * 0.015f, "PilotoVerde", false);
        Prim(PrimitiveType.Cylinder, "Lanza_Vapor", root.transform, new Vector3(-0.22f, 0.2f, 0.19f), new Vector3(0.012f, 0.09f, 0.012f), "Cromo", false, new Vector3(15f, 0, 0));
        WorldText(root.transform, "VALDEENCINAS", new Vector3(0, 0.3f, 0.168f), new Vector3(0, 180, 0), new Vector2(0.45f, 0.06f), 6, Color.white);
        var spawn = Empty("Salida", root.transform, new Vector3(0, 0.115f, 0.17f));
        var stream = Prim(PrimitiveType.Cylinder, "Chorro", root.transform, new Vector3(0, 0.16f, 0.19f), new Vector3(0.006f, 0.04f, 0.006f), "Cafe", false);
        root.AddComponent<AudioSource>().playOnAwake = false;

        DelayedDispenser d = root.AddComponent<DelayedDispenser>();
        d.itemPrefab = P["Taza_Cafe"].GetComponent<Grabbable>();
        d.spawnPoint = spawn.transform;
        d.poolSize = 4;
        d.actionText = "hacerte un café";
        d.prepareTime = 2.2f;
        d.sound = GameAudio.Sfx.Grind;
        d.effect = Steam(root.transform, new Vector3(-0.22f, 0.12f, 0.2f));
        d.stream = stream;
        d.readyMessage = "Café listo. ¡Cuidado, que quema!";
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Grifo de cerveza de barra. Tira la caña con espera y la deja en la rejilla.</summary>
    static void BeerTap()
    {
        var root = Empty("Grifo_Cerveza", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Columna", root.transform, new Vector3(0, 0.2f, 0), new Vector3(0.07f, 0.2f, 0.07f), "Cromo");
        Box("Cabezal", root.transform, new Vector3(0, 0.41f, 0.01f), new Vector3(0.3f, 0.07f, 0.08f), "Cromo");
        Box("Rotulo", root.transform, new Vector3(0, 0.41f, 0.052f), new Vector3(0.22f, 0.05f, 0.005f), "Amarillo", false);
        foreach (float x in new[] { -0.09f, 0.09f })
        {
            Prim(PrimitiveType.Cylinder, "Mando", root.transform, new Vector3(x, 0.5f, 0.03f), new Vector3(0.025f, 0.07f, 0.025f), "Negro", false);
            Prim(PrimitiveType.Cylinder, "Canilla", root.transform, new Vector3(x, 0.355f, 0.05f), new Vector3(0.018f, 0.03f, 0.018f), "Cromo", false);
        }
        Box("Rejilla", root.transform, new Vector3(0, 0.008f, 0.05f), new Vector3(0.36f, 0.016f, 0.14f), "Cromo");
        var spawn = Empty("Salida", root.transform, new Vector3(-0.09f, 0.02f, 0.05f));
        var stream = Prim(PrimitiveType.Cylinder, "Chorro", root.transform, new Vector3(-0.09f, 0.2f, 0.05f), new Vector3(0.008f, 0.13f, 0.008f), "Cerveza", false);
        root.AddComponent<AudioSource>().playOnAwake = false;

        DelayedDispenser d = root.AddComponent<DelayedDispenser>();
        d.itemPrefab = P["Cana_Cerveza"].GetComponent<Grabbable>();
        d.spawnPoint = spawn.transform;
        d.poolSize = 4;
        d.actionText = "tirarte una caña";
        d.prepareTime = 2.6f;
        d.sound = GameAudio.Sfx.Pour;
        d.stream = stream;
        d.readyMessage = "Caña tirada. ¡Salud!";
        SavePrefab(root, "Mobiliario");
    }

    static void CashRegisterPrefab()
    {
        var root = Empty("Caja_Registradora", null, Vector3.zero);
        Box("Base", root.transform, new Vector3(0, 0.05f, 0), new Vector3(0.38f, 0.1f, 0.38f), "Negro");
        var drawer = Empty("Cajon", root.transform, Vector3.zero);
        Box("Frente_Cajon", drawer.transform, new Vector3(0, 0.05f, -0.18f), new Vector3(0.34f, 0.07f, 0.03f), "Negro", false);
        Box("Billetes", drawer.transform, new Vector3(0, 0.07f, -0.08f), new Vector3(0.3f, 0.02f, 0.18f), "VerdeClub", false);
        Box("Teclado", root.transform, new Vector3(0, 0.14f, -0.02f), new Vector3(0.32f, 0.07f, 0.24f), "Gramola", false, new Vector3(-18f, 0, 0));
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 4; c++)
                Box($"Tecla_{r}{c}", root.transform, new Vector3(-0.1f + c * 0.065f, 0.18f - r * 0.016f, -0.07f + r * 0.05f), new Vector3(0.045f, 0.015f, 0.035f), "BlancoBrillo", false, new Vector3(-18f, 0, 0));
        Box("Visor", root.transform, new Vector3(0, 0.27f, 0.08f), new Vector3(0.2f, 0.08f, 0.03f), "Negro", false);
        Box("Pie_Visor", root.transform, new Vector3(0, 0.2f, 0.09f), new Vector3(0.04f, 0.08f, 0.03f), "Negro", false);
        Text display = WorldText(root.transform, "0,00 €", new Vector3(0, 0.27f, 0.064f), Vector3.zero, new Vector2(0.18f, 0.06f), 7, new Color(0.4f, 1f, 0.5f));
        CashRegister cr = root.AddComponent<CashRegister>();
        cr.drawer = drawer.transform;
        cr.display = display;
        SavePrefab(root, "Mobiliario");
    }

    static Texture2D TvTexture(string capture)
    {
        string src = $"{DocsRoot}/{capture}";
        if (!File.Exists(src)) return null;
        string dst = $"{ArtRoot}/Texturas/TV_{capture}";
        File.Copy(src, dst, true);
        AssetDatabase.ImportAsset(dst);
        var imp = (TextureImporter)AssetImporter.GetAtPath(dst);
        imp.maxTextureSize = 512;
        imp.mipmapEnabled = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
    }

    /// <summary>Tele de pared (pantalla hacia -Z).</summary>
    static void TelevisionPrefab()
    {
        var root = Empty("Television", null, Vector3.zero);
        Box("Marco", root.transform, new Vector3(0, 0, 0), new Vector3(1.12f, 0.66f, 0.05f), "Negro");
        Box("Soporte", root.transform, new Vector3(0, 0, 0.05f), new Vector3(0.3f, 0.2f, 0.06f), "Metal", false);
        var screen = Prim(PrimitiveType.Quad, "Pantalla", root.transform, new Vector3(0, 0.01f, -0.0265f), new Vector3(1.04f, 0.585f, 1f), "PantallaApagada", false);
        var lightGo = Empty("Brillo", root.transform, new Vector3(0, 0, -0.5f));
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 3.2f;
        l.intensity = 0.6f;
        l.color = new Color(0.7f, 0.82f, 1f);
        l.shadows = LightShadows.None;
        Text caption = WorldText(root.transform, "", new Vector3(0, -0.235f, -0.028f), Vector3.zero, new Vector2(1f, 0.09f), 7, Color.white, FontStyle.Bold);
        caption.gameObject.SetActive(false);
        root.AddComponent<AudioSource>().playOnAwake = false;

        Television tv = root.AddComponent<Television>();
        tv.screen = screen.GetComponent<Renderer>();
        tv.glow = l;
        tv.captionText = caption;
        tv.offMaterial = M["PantallaApagada"];
        tv.screenMaterial = M["PantallaTV"];
        tv.channels = new[]
        {
            new Television.Channel { name = "Canal Golf", image = TvTexture("captura_hoyo2.png"), caption = "EN DIRECTO · Hoyo 2 «La Fuente»: ¿quién se atreve con el lago?" },
            new Television.Channel { name = "Resumen de la jornada", image = TvTexture("captura_hoyo1.png"), caption = "RESUMEN · Hoyo 1 «El Encinar», par 3, 35 m" },
            new Television.Channel { name = "El tiempo", image = TvTexture("vista_cenital.png"), caption = "EL TIEMPO · Soleado, viento flojo del oeste. Ideal para jugar." },
            new Television.Channel { name = "Teletienda", image = TvTexture("captura_terraza.png"), caption = "TELETIENDA · Gorra del club por solo 18 €. ¡Llame ya!" },
        };
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Grifo con chorro y salpicadura (frente hacia +Z). 'basin' añade el lavabo con pedestal y espejo.</summary>
    static void TapPrefab(string name, bool basin)
    {
        var root = Empty(name, null, Vector3.zero);
        float top = basin ? 0.85f : 0f;
        if (basin)
        {
            Prim(PrimitiveType.Cylinder, "Pedestal", root.transform, new Vector3(0, 0.36f, 0), new Vector3(0.16f, 0.36f, 0.16f), "Porcelana");
            MeshPart("Pila", root.transform, new Vector3(0, top - 0.16f, 0.02f), BowlMesh(), "Porcelana");
            var bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, top - 0.08f, 0.02f);
            bc.size = new Vector3(0.52f, 0.16f, 0.5f);
            Box("Espejo", root.transform, new Vector3(0, 1.55f, -0.24f), new Vector3(0.5f, 0.7f, 0.015f), "Cromo", false);
            Box("Marco_Espejo", root.transform, new Vector3(0, 1.55f, -0.25f), new Vector3(0.56f, 0.76f, 0.01f), "MaderaOscura", false);
            Box("Jabonera", root.transform, new Vector3(0.3f, top, -0.2f), new Vector3(0.1f, 0.03f, 0.07f), "Porcelana", false);
        }
        else
        {
            Box("Seno", root.transform, new Vector3(0, 0.004f, 0.02f), new Vector3(0.42f, 0.008f, 0.3f), "Metal", false);
            Box("Desague", root.transform, new Vector3(0, 0.009f, 0.02f), new Vector3(0.05f, 0.002f, 0.05f), "Negro", false);
        }
        Prim(PrimitiveType.Cylinder, "Base_Grifo", root.transform, new Vector3(0, top + 0.07f, -0.16f), new Vector3(0.035f, 0.07f, 0.035f), "Cromo");
        Box("Cano", root.transform, new Vector3(0, top + 0.14f, -0.09f), new Vector3(0.025f, 0.025f, 0.15f), "Cromo", false);
        var handle = Empty("Maneta", root.transform, new Vector3(0, top + 0.155f, -0.16f));
        Box("Palanca", handle.transform, new Vector3(0, 0, -0.04f), new Vector3(0.018f, 0.015f, 0.08f), "Cromo", false);
        var stream = Prim(PrimitiveType.Cylinder, "Chorro", root.transform, new Vector3(0, top + 0.07f, -0.02f), new Vector3(0.014f, 0.065f, 0.014f), "ChorroAgua", false);
        var fx = Empty("Salpicadura", root.transform, new Vector3(0, top - (basin ? 0.1f : 0f) + 0.01f, -0.02f));
        fx.transform.localRotation = Quaternion.Euler(-90f, 0, 0);
        ParticleSystem ps = Burst(fx, new Color(0.85f, 0.95f, 1f, 0.6f), new Color(0.7f, 0.85f, 1f, 0.4f), 0, 0.35f, 0.4f, 0.9f, 0.01f, 0.025f, 1f, 35f);
        var main = ps.main;
        main.loop = true;
        var em = ps.emission;
        em.rateOverTime = 40f;
        em.SetBursts(new ParticleSystem.Burst[0]);
        root.AddComponent<AudioSource>().playOnAwake = false;
        WaterTap tap = root.AddComponent<WaterTap>();
        tap.label = basin ? "el grifo del lavabo" : "el grifo";
        tap.stream = stream;
        tap.splash = ps;
        tap.handle = handle.transform;
        SavePrefab(root, "Mobiliario");
    }

    static void BellPrefab()
    {
        var root = Empty("Timbre", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Base", root.transform, new Vector3(0, 0.006f, 0), new Vector3(0.09f, 0.006f, 0.09f), "MaderaOscura", false);
        Prim(PrimitiveType.Sphere, "Campana", root.transform, new Vector3(0, 0.014f, 0), new Vector3(0.075f, 0.05f, 0.075f), "Oro", false);
        var button = Prim(PrimitiveType.Cylinder, "Pulsador", root.transform, new Vector3(0, 0.045f, 0), new Vector3(0.012f, 0.008f, 0.012f), "Cromo", false);
        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, 0.03f, 0);
        bc.size = new Vector3(0.14f, 0.07f, 0.14f);
        root.AddComponent<ServiceBell>().button = button.transform;
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Botellero de pared con espejo (frente hacia -Z), 4,6 m.</summary>
    static void BottleShelf()
    {
        var root = Empty("Botellero", null, Vector3.zero);
        float w = 4.6f;
        Box("Fondo", root.transform, new Vector3(0, 1.6f, 0.0f), new Vector3(w, 1.05f, 0.03f), "MaderaOscura", false);
        Box("Espejo", root.transform, new Vector3(0, 1.6f, -0.02f), new Vector3(w - 0.2f, 0.85f, 0.01f), "Cromo", false);
        string[] glass = { "VidrioVerde", "VidrioAmbar", "VidrioClaro", "VidrioAmbar", "VidrioVerde" };
        var rnd = new System.Random(19);
        foreach (float y in new[] { 1.22f, 1.62f })
        {
            Box("Balda", root.transform, new Vector3(0, y - 0.015f, -0.1f), new Vector3(w - 0.1f, 0.03f, 0.2f), "Marmol", false);
            for (float x = -w / 2f + 0.2f; x < w / 2f - 0.15f; x += 0.15f + (float)rnd.NextDouble() * 0.06f)
            {
                bool wine = rnd.NextDouble() < 0.4;
                string mat = glass[rnd.Next(glass.Length)];
                float s = 0.9f + (float)rnd.NextDouble() * 0.25f;
                var b = MeshPart("Botella", root.transform, new Vector3(x, y, -0.1f), wine ? WineBottleMesh() : BottleMesh(), mat, new Vector3(s, s * (wine ? 1f : 1.05f), s));
                Prim(PrimitiveType.Cylinder, "Etiqueta", b.transform, new Vector3(0, 0.09f, 0), new Vector3(0.074f, 0.035f, 0.074f), rnd.NextDouble() < 0.5 ? "Etiqueta" : "Blanco", false);
            }
        }
        // Copas colgadas boca abajo en la balda de arriba
        for (int i = 0; i < 8; i++)
            MeshPart("Copa", root.transform, new Vector3(-1.9f + i * 0.12f, 2.05f, -0.12f), GlassMesh(), "VidrioClaro", new Vector3(0.8f, -0.8f, 0.8f));
        Box("Balda_Copas", root.transform, new Vector3(0, 2.07f, -0.1f), new Vector3(w - 0.1f, 0.03f, 0.22f), "MaderaOscura", false);
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Mueble bajo de detrás de la barra (frente hacia +Z) con encimera de mármol.</summary>
    static void BackCounter()
    {
        var root = Empty("Mueble_Trasbarra", null, Vector3.zero);
        float w = 4.6f;
        Box("Cuerpo", root.transform, new Vector3(0, 0.44f, 0), new Vector3(w, 0.88f, 0.38f), "MaderaOscura");
        Box("Encimera", root.transform, new Vector3(0, 0.895f, 0.01f), new Vector3(w + 0.02f, 0.03f, 0.42f), "Marmol");
        for (int i = 0; i < 6; i++)
        {
            float x = -w / 2f + 0.38f + i * (w - 0.76f) / 5f;
            Box("Puerta_" + i, root.transform, new Vector3(x, 0.45f, 0.192f), new Vector3(0.7f, 0.74f, 0.01f), "MaderaSuelo", false);
            Box("Tirador_" + i, root.transform, new Vector3(x + 0.28f, 0.7f, 0.2f), new Vector3(0.015f, 0.12f, 0.015f), "Cromo", false);
        }
        SavePrefab(root, "Mobiliario");
    }

    static void ChalkBoard()
    {
        var root = Empty("Pizarra_Menu", null, Vector3.zero);
        Box("Marco", root.transform, Vector3.zero, new Vector3(0.95f, 0.75f, 0.04f), "MarcoCuadro");
        Box("Pizarra", root.transform, new Vector3(0, 0, -0.021f), new Vector3(0.87f, 0.67f, 0.005f), "Pizarra", false);
        WorldText(root.transform, "HOY", new Vector3(0, 0.25f, -0.025f), Vector3.zero, new Vector2(0.8f, 0.12f), 9, new Color(1f, 0.95f, 0.75f), FontStyle.BoldAndItalic);
        WorldText(root.transform, "Café ........ 1,50\nCaña ........ 2,50\nRefresco .... 2,20\nPincho de tortilla 2,80\nBocadillo de lomo 4,80",
            new Vector3(0, -0.06f, -0.025f), Vector3.zero, new Vector2(0.8f, 0.45f), 6, new Color(0.95f, 0.95f, 0.92f), FontStyle.Italic);
        InfoPoint ip = root.AddComponent<InfoPoint>();
        ip.title = "Pizarra del Hoyo 19";
        ip.body = "Café ............... 1,50 €\nCaña ............... 2,50 €\nRefresco ......... 2,20 €\nPincho de tortilla ... 2,80 €\nBocadillo de lomo ... 4,80 €\n\nPídeselo a Paco: habla con él y elige «¿Me pones algo de beber?». Se paga en la caja.";
        ip.verb = "leer";
        SavePrefab(root, "Mobiliario");
    }

    static void Picture(string name, string capture, string title, string body)
    {
        var root = Empty(name, null, Vector3.zero);
        Box("Marco", root.transform, Vector3.zero, new Vector3(0.72f, 0.52f, 0.035f), "MarcoCuadro");
        Box("Paspartu", root.transform, new Vector3(0, 0, -0.018f), new Vector3(0.64f, 0.44f, 0.004f), "Blanco", false);
        Texture2D tex = TvTexture(capture);
        var img = Prim(PrimitiveType.Quad, "Imagen", root.transform, new Vector3(0, 0, -0.021f), new Vector3(0.56f, 0.36f, 1f), null, false);
        var m = new Material(Shader.Find("Standard")) { name = "Cuadro_" + name, mainTexture = tex };
        m.SetFloat("_Glossiness", 0.55f);
        SaveMat(m);
        img.GetComponent<Renderer>().sharedMaterial = m;
        InfoPoint ip = root.AddComponent<InfoPoint>();
        ip.title = title;
        ip.body = body;
        ip.verb = "mirar";
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Lámpara colgante (pivote en el techo).</summary>
    static void PendantLamp()
    {
        var root = Empty("Lampara_Colgante", null, Vector3.zero);
        Prim(PrimitiveType.Cylinder, "Florón", root.transform, new Vector3(0, -0.01f, 0), new Vector3(0.1f, 0.01f, 0.1f), "Negro", false);
        Prim(PrimitiveType.Cylinder, "Cable", root.transform, new Vector3(0, -0.4f, 0), new Vector3(0.008f, 0.4f, 0.008f), "Negro", false);
        MeshPart("Pantalla", root.transform, new Vector3(0, -0.84f, 0), ShadeMesh(), "VerdeClub");
        Prim(PrimitiveType.Sphere, "Bombilla", root.transform, new Vector3(0, -0.93f, 0), Vector3.one * 0.08f, "LamparaOn", false);
        var lightGo = Empty("Luz", root.transform, new Vector3(0, -1.0f, 0));
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Spot;
        l.spotAngle = 120f;
        l.innerSpotAngle = 60f;
        l.range = 4f;
        l.intensity = 1.8f;
        l.color = new Color(1f, 0.85f, 0.65f);
        l.shadows = LightShadows.None;
        lightGo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        SavePrefab(root, "Mobiliario");
    }

    static void NapkinHolder()
    {
        var root = Empty("Servilletero", null, Vector3.zero);
        Box("Base", root.transform, new Vector3(0, 0.005f, 0), new Vector3(0.12f, 0.01f, 0.08f), "Cromo", false);
        Box("Servilletas", root.transform, new Vector3(0, 0.05f, 0), new Vector3(0.1f, 0.08f, 0.06f), "Blanco", false);
        Box("Lado_A", root.transform, new Vector3(0, 0.05f, 0.033f), new Vector3(0.12f, 0.09f, 0.004f), "Cromo", false);
        Box("Lado_B", root.transform, new Vector3(0, 0.05f, -0.033f), new Vector3(0.12f, 0.09f, 0.004f), "Cromo", false);
        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, 0.05f, 0);
        bc.size = new Vector3(0.12f, 0.1f, 0.08f);
        InfoPoint ip = root.AddComponent<InfoPoint>();
        ip.title = "Servilletero";
        ip.body = "«Gracias por no tirar las servilletas al suelo.»\nAlguien ha apuntado debajo, a boli: «hoyo en uno de Paco, 1998».";
        ip.verb = "mirar";
        SavePrefab(root, "Mobiliario");
    }

    /// <summary>Todos los props de cafetería (después de las bebidas, que los dispensadores usan).</summary>
    static void CafeProps()
    {
        CoffeeMachine();
        BeerTap();
        CashRegisterPrefab();
        TelevisionPrefab();
        TapPrefab("Lavabo", true);
        TapPrefab("Grifo_Bar", false);
        BellPrefab();
        BottleShelf();
        BackCounter();
        ChalkBoard();
        Picture("Cuadro_Hoyo1", "captura_hoyo1.png", "Foto: Hoyo 1 «El Encinar»", "Par 3, unos 35 m entre encinas. La foto la hizo un socio el día de la inauguración.");
        Picture("Cuadro_Cabana", "captura_cabana.png", "Foto: La Cabaña", "El bar de Marta, entre el hoyo 1 y el 2. Dicen que su limonada es la mejor de la sierra.");
        PendantLamp();
        NapkinHolder();
    }

    /// <summary>Añade un asiento (Seat) a un prefab: sitPoint a la altura del asiento mirando a 'yaw'.</summary>
    static Seat AddSeat(GameObject root, Vector3 sitLocal, float yaw, string label)
    {
        var sp = Empty("Punto_Sentarse", root.transform, sitLocal, yaw);
        Seat s = root.AddComponent<Seat>();
        s.sitPoint = sp.transform;
        s.label = label;
        return s;
    }
}
