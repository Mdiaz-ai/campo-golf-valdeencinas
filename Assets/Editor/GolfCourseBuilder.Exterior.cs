using UnityEditor;
using UnityEngine;

/// <summary>
/// Elementos del exterior que iban por detrás del resto en realismo:
/// agua con ondas y reflejos, fuente torneada, marcas de salida y carteles con marco y tejadillo.
/// </summary>
public static partial class GolfCourseBuilder
{
    // =====================================================================
    //  Agua
    // =====================================================================
    static Material WaterMaterial()
    {
        var m = new Material(Shader.Find("GolfClub/Agua")) { name = "Agua" };
        m.SetTexture("_WaveTex", WaveNormalTexture());
        m.SetColor("_ShallowColor", new Color(0.17f, 0.29f, 0.25f));
        m.SetColor("_DeepColor", new Color(0.05f, 0.12f, 0.13f));
        m.SetFloat("_WaveScale", 5f);
        m.SetFloat("_WaveStrength", 0.55f);
        m.SetFloat("_WaveSpeed", 0.035f);
        m.SetFloat("_MinAlpha", 0.6f);
        m.SetFloat("_Glossiness", 0.94f);
        m.renderQueue = 3000;
        SaveMat(m);

        // La lámina de la fuente: ondas más pequeñas y más rápidas (el chorro la agita)
        var f = new Material(m) { name = "AguaFuente" };
        f.SetFloat("_WaveScale", 1.2f);
        f.SetFloat("_WaveStrength", 0.8f);
        f.SetFloat("_WaveSpeed", 0.12f);
        f.SetFloat("_MinAlpha", 0.45f);
        SaveMat(f);
        return m;
    }

    /// <summary>
    /// Normal map de ondas, sin costuras: suma de senos con frecuencias enteras
    /// (así la textura se repite sin que se note el corte). Normal en RGB, espacio tangente.
    /// </summary>
    static Texture2D WaveNormalTexture()
    {
        const int size = 256;
        var rnd = new System.Random(1987);
        const int waves = 28;
        var fx = new int[waves]; var fy = new int[waves]; var amp = new float[waves]; var ph = new float[waves];
        for (int k = 0; k < waves; k++)
        {
            do { fx[k] = rnd.Next(-9, 10); fy[k] = rnd.Next(-9, 10); } while (fx[k] == 0 && fy[k] == 0);
            float f = Mathf.Sqrt(fx[k] * fx[k] + fy[k] * fy[k]);
            amp[k] = (0.6f + (float)rnd.NextDouble() * 0.4f) / (f * f);   // ondas grandes suaves, pequeñas finas
            ph[k] = (float)rnd.NextDouble() * Mathf.PI * 2f;
        }

        var dx = new float[size * size]; var dy = new float[size * size];
        float max = 0f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size, gx = 0f, gy = 0f;
                for (int k = 0; k < waves; k++)
                {
                    float c = Mathf.Cos(2f * Mathf.PI * (fx[k] * u + fy[k] * v) + ph[k]) * amp[k] * 2f * Mathf.PI;
                    gx += c * fx[k];
                    gy += c * fy[k];
                }
                dx[y * size + x] = gx; dy[y * size + x] = gy;
                max = Mathf.Max(max, Mathf.Abs(gx), Mathf.Abs(gy));
            }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Agua_Ondas", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        var px = new Color[size * size];
        for (int i = 0; i < px.Length; i++)
        {
            Vector3 n = new Vector3(-dx[i] / max, -dy[i] / max, 1f).normalized;
            px[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        }
        tex.SetPixels(px);
        tex.Apply(true, false);
        EnsureFolder(ArtRoot + "/Texturas");
        AssetDatabase.CreateAsset(tex, $"{ArtRoot}/Texturas/Agua_Ondas.asset");
        return tex;
    }

    // =====================================================================
    //  Fuente de piedra torneada
    // =====================================================================
    static void Fountain()
    {
        var root = Empty("Fuente", null, Vector3.zero);

        // Pilón: pared exterior con moldura, borde, pared interior y fondo
        MeshPart("Pilon", root.transform, Vector3.zero, Lathe("Fuente_Pilon", new[]
        {
            R(-0.3f, 1.5f), R(0f, 1.5f), R(0.06f, 1.6f), R(0.12f, 1.6f), R(0.38f, 1.58f), R(0.42f, 1.65f), R(0.5f, 1.66f),
            R(0.54f, 1.6f), R(0.55f, 1.45f), R(0.52f, 1.39f), R(0.2f, 1.38f), R(0.15f, 1.3f), R(0.14f, 0.6f), R(0.14f, 0f)
        }, 40), "PiedraClara");
        root.AddComponent<MeshCollider>().sharedMesh = Lathe("Fuente_Pilon", null, 40);   // ya está en caché
        var colCol = root.AddComponent<CapsuleCollider>();
        colCol.center = new Vector3(0, 1f, 0);
        colCol.radius = 0.3f;
        colCol.height = 2f;
        MeshPart("Lamina", root.transform, new Vector3(0, 0.44f, 0), Lathe("Fuente_Lamina", new[] { R(0f, 1.39f), R(0f, 0f) }, 40), "AguaFuente");

        // Fuste abalaustrado y taza superior
        MeshPart("Columna", root.transform, Vector3.zero, Lathe("Fuente_Columna", new[]
        {
            R(0.1f, 0.42f), R(0.22f, 0.42f), R(0.26f, 0.34f), R(0.34f, 0.26f), R(0.6f, 0.2f), R(0.85f, 0.19f),
            R(1.0f, 0.24f), R(1.12f, 0.27f), R(1.24f, 0.22f), R(1.32f, 0.16f), R(1.42f, 0.15f)
        }, 28), "PiedraClara");
        MeshPart("Taza", root.transform, Vector3.zero, Lathe("Fuente_Taza", new[]
        {
            R(1.42f, 0.15f), R(1.47f, 0.3f), R(1.55f, 0.7f), R(1.63f, 0.95f), R(1.7f, 1.06f), R(1.76f, 1.08f),
            R(1.78f, 1.02f), R(1.74f, 0.98f), R(1.66f, 0.7f), R(1.62f, 0.3f), R(1.61f, 0f)
        }, 36), "PiedraClara");
        MeshPart("Lamina_Taza", root.transform, new Vector3(0, 1.72f, 0), Lathe("Fuente_Lamina_Taza", new[] { R(0f, 0.97f), R(0f, 0f) }, 36), "AguaFuente");
        MeshPart("Remate", root.transform, Vector3.zero, Lathe("Fuente_Remate", new[]
        {
            R(1.6f, 0.11f), R(1.7f, 0.12f), R(1.76f, 0.09f), R(1.8f, 0.13f), R(1.86f, 0.13f), R(1.92f, 0.08f), R(1.98f, 0.05f), R(2.0f, 0f)
        }, 20), "PiedraClara");

        var jet = Empty("Chorro", root.transform, new Vector3(0, 2.0f, 0));
        jet.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystem ps = Burst(jet, new Color(0.85f, 0.95f, 1f, 0.8f), new Color(0.6f, 0.8f, 1f, 0.6f), 0, 1.4f, 4.5f, 5.5f, 0.08f, 0.16f, 1.1f, 9f);
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.maxParticles = 400;
        var em = ps.emission;
        em.rateOverTime = 140f;
        em.SetBursts(new ParticleSystem.Burst[0]);

        // Cortina de agua que cae del borde de la taza al pilón
        var curtain = Empty("Cortina", root.transform, new Vector3(0, 1.74f, 0));
        curtain.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        ParticleSystem cs = Burst(curtain, new Color(0.85f, 0.95f, 1f, 0.55f), new Color(0.7f, 0.85f, 1f, 0.4f), 0, 0.6f, 0.3f, 0.6f, 0.05f, 0.09f, 0.9f, 0f);
        var cm = cs.main;
        cm.loop = true;
        cm.playOnAwake = true;
        cm.maxParticles = 300;
        cm.gravityModifier = 1f;
        var ce = cs.emission;
        ce.rateOverTime = 160f;
        ce.SetBursts(new ParticleSystem.Burst[0]);
        var shape = cs.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.07f;
        shape.radiusThickness = 0f;

        var src = root.AddComponent<AudioSource>();
        src.playOnAwake = false;
        AmbientSound amb = root.AddComponent<AmbientSound>();
        amb.loop = GameAudio.Loop.Water;
        amb.volume = 0.7f;
        amb.maxDistance = 28f;
        root.AddComponent<MapMarker>().color = new Color(0.4f, 0.8f, 1f);
        SavePrefab(root, "Campo");
    }

    // =====================================================================
    //  Salida de cada hoyo: marcas de plástico con forma de seta y cartel de madera
    // =====================================================================
    static void TeeBoxPrefab()
    {
        var root = Empty("Tee_Salida", null, Vector3.zero);
        Mesh marker = Lathe("Marca_Salida", new[] { R(0f, 0.07f), R(0.015f, 0.085f), R(0.05f, 0.083f), R(0.09f, 0.065f), R(0.115f, 0.035f), R(0.125f, 0f) }, 20);
        foreach (float x in new[] { -1.5f, 1.5f })
        {
            var m = MeshPart(x < 0 ? "Marca_I" : "Marca_D", root.transform, new Vector3(x, 0f, 0), marker, "PlasticoAzul");
            m.AddComponent<SphereCollider>().radius = 0.09f;
            MeshPart("Pincho", m.transform, new Vector3(0, -0.06f, 0), Lathe("Marca_Pincho", new[] { R(0f, 0f), R(0.06f, 0.012f), R(0.07f, 0f) }, 8), "Metal");
        }
        Prim(PrimitiveType.Cylinder, "Tee", root.transform, new Vector3(0, 0.03f, 0), new Vector3(0.02f, 0.03f, 0.02f), "Blanco", false);
        var sign = Empty("Cartel", root.transform, new Vector3(2.6f, 0f, -1.2f));
        Box("Poste", sign.transform, new Vector3(0, 0.6f, 0), new Vector3(0.09f, 1.2f, 0.09f), "MaderaOscura");
        Box("Tabla", sign.transform, new Vector3(0, 1.25f, 0), new Vector3(0.9f, 0.6f, 0.05f), "VerdeClub");
        SignFrame(sign.transform, new Vector3(0, 1.25f, 0), 0.9f, 0.6f);
        WorldText(sign.transform, "HOYO", new Vector3(0, 1.25f, -0.03f), Vector3.zero, new Vector2(0.85f, 0.55f), 14, Color.white);
        WorldText(sign.transform, "HOYO", new Vector3(0, 1.25f, 0.03f), new Vector3(0, 180, 0), new Vector2(0.85f, 0.55f), 14, Color.white);
        root.AddComponent<TeeBox>();
        SavePrefab(root, "Campo");
    }

    static void InfoSign()
    {
        var root = Empty("Cartel_Info", null, Vector3.zero);
        Box("Poste_I", root.transform, new Vector3(-0.58f, 0.85f, 0), new Vector3(0.09f, 1.7f, 0.09f), "MaderaOscura");
        Box("Poste_D", root.transform, new Vector3(0.58f, 0.85f, 0), new Vector3(0.09f, 1.7f, 0.09f), "MaderaOscura");
        Box("Tabla", root.transform, new Vector3(0, 1.35f, 0), new Vector3(1.2f, 0.75f, 0.04f), "VerdeClub");
        SignFrame(root.transform, new Vector3(0, 1.35f, 0), 1.2f, 0.75f);
        // Tejadillo a dos aguas
        foreach (int s in new[] { -1, 1 })
            Box("Tejadillo_" + (s < 0 ? "F" : "T"), root.transform, new Vector3(0, 1.84f, 0.09f * s), new Vector3(1.45f, 0.03f, 0.22f), "MaderaOscura", false, new Vector3(-28f * s, 0, 0));
        Box("Cumbrera", root.transform, new Vector3(0, 1.89f, 0), new Vector3(1.47f, 0.04f, 0.05f), "MaderaOscura", false);
        WorldText(root.transform, "i", new Vector3(0, 1.35f, -0.03f), Vector3.zero, new Vector2(1.1f, 0.65f), 16, Color.white);
        root.AddComponent<InfoPoint>();
        SavePrefab(root, "Campo");
    }

    /// <summary>Marco de listones alrededor de una tabla (por las dos caras).</summary>
    static void SignFrame(Transform parent, Vector3 c, float w, float h)
    {
        const float t = 0.045f, d = 0.07f;
        Box("Marco_Sup", parent, c + new Vector3(0, h / 2f + t / 2f, 0), new Vector3(w + 2 * t, t, d), "MaderaOscura", false);
        Box("Marco_Inf", parent, c - new Vector3(0, h / 2f + t / 2f, 0), new Vector3(w + 2 * t, t, d), "MaderaOscura", false);
        Box("Marco_Izq", parent, c - new Vector3(w / 2f + t / 2f, 0, 0), new Vector3(t, h, d), "MaderaOscura", false);
        Box("Marco_Der", parent, c + new Vector3(w / 2f + t / 2f, 0, 0), new Vector3(t, h, d), "MaderaOscura", false);
    }
}
