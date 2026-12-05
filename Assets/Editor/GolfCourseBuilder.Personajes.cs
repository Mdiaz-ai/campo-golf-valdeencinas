using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Personajes (NPC) hechos por nosotros. En vez de cápsulas, cada parte del cuerpo es una malla
/// "torneada" (lathe): una serie de secciones elípticas a distintas alturas, como un torno de alfarero.
/// Así el torso se estrecha en la cintura, la cabeza tiene mandíbula y las piernas se afinan hacia
/// el tobillo. El esqueleto son pivotes vacíos (caderas, columna, pecho, cuello, cabeza, hombros,
/// codos, muslos y rodillas) que anima NpcAnimator por código.
/// </summary>
public static partial class GolfCourseBuilder
{
    const string MeshRoot = ArtRoot + "/Mallas";

    enum Hair { Short, Bun, Ponytail, Cap, Bald }

    class HumanSpec
    {
        public string name;
        public bool female;
        public string skin = "Piel", hairMat = "Pelo", iris = "IrisMarron";
        public string shirt = "PoloAzul", pants = "Chinos", shoes = "Cuero";
        public Hair hair = Hair.Short;
        public bool longSleeves, apron, vest, nameTag, mustache;
        public string capMat = "VerdeClub";
        public float height = 1f;
        public NpcAnimator.Mode mode = NpcAnimator.Mode.Stand;
        public bool receptionist;
        public string handProp;   // "Paño", "Palo"
    }

    // ---------------------------------------------------------------
    //  Malla torneada: x = y, y = radio X, z = radio Z, w = desplazamiento en Z
    // ---------------------------------------------------------------
    static readonly Dictionary<string, Mesh> meshCache = new Dictionary<string, Mesh>();

    static Vector4 R(float y, float r, float oz = 0f) => new Vector4(y, r, r, oz);
    static Vector4 E(float y, float rx, float rz, float oz = 0f) => new Vector4(y, rx, rz, oz);

    static Mesh Lathe(string name, Vector4[] profile, int sides = 20, bool doubleSided = false)
    {
        if (meshCache.TryGetValue(name, out Mesh cached) && cached != null) return cached;
        var v = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i < profile.Length; i++)
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2f;
                Vector4 p = profile[i];
                v.Add(new Vector3(Mathf.Cos(a) * p.y, p.x, Mathf.Sin(a) * p.z + p.w));
            }
        for (int i = 0; i < profile.Length - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = i * sides + s, b = i * sides + (s + 1) % sides;
                int c = (i + 1) * sides + s, d = (i + 1) * sides + (s + 1) % sides;
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(v);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        if (doubleSided)
        {
            var normals = new List<Vector3>();
            mesh.GetNormals(normals);
            int n = v.Count;
            var v2 = new List<Vector3>(v);
            v2.AddRange(v);
            var n2 = new List<Vector3>(normals);
            foreach (Vector3 nn in normals) n2.Add(-nn);
            var t2 = new List<int>(tris);
            for (int k = 0; k < tris.Count; k += 3) t2.AddRange(new[] { tris[k] + n, tris[k + 2] + n, tris[k + 1] + n });
            mesh.Clear();
            mesh.SetVertices(v2);
            mesh.SetNormals(n2);
            mesh.SetTriangles(t2, 0);
        }
        mesh.RecalculateBounds();
        EnsureFolder(MeshRoot);
        AssetDatabase.CreateAsset(mesh, $"{MeshRoot}/{name}.asset");
        meshCache[name] = mesh;
        return mesh;
    }

    static GameObject MeshPart(string name, Transform parent, Vector3 pos, Mesh mesh, string mat, Vector3? scale = null, Vector3? euler = null)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        if (scale.HasValue) go.transform.localScale = scale.Value;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = M[mat];
        return go;
    }

    // ---------------------------------------------------------------
    //  Materiales de personajes, ropa y bar
    // ---------------------------------------------------------------
    static void CreateCharacterMaterials()
    {
        meshCache.Clear();
        // Piel y pelo
        Mat("PielClara", new Color(0.95f, 0.79f, 0.68f), 0.35f);
        Mat("PielMedia", new Color(0.8f, 0.6f, 0.46f), 0.35f);
        Mat("PielOscura", new Color(0.46f, 0.31f, 0.22f), 0.38f);
        Mat("PeloNegro", new Color(0.05f, 0.045f, 0.04f), 0.35f);
        Mat("PeloRubio", new Color(0.72f, 0.57f, 0.33f), 0.3f);
        Mat("PeloCanoso", new Color(0.66f, 0.65f, 0.63f), 0.3f);
        Mat("PeloCastano", new Color(0.42f, 0.27f, 0.15f), 0.3f);
        Mat("OjoBlanco", new Color(0.95f, 0.94f, 0.9f), 0.85f);
        Mat("IrisMarron", new Color(0.28f, 0.16f, 0.07f), 0.9f);
        Mat("IrisAzul", new Color(0.25f, 0.45f, 0.65f), 0.9f);
        Mat("IrisVerde", new Color(0.3f, 0.45f, 0.25f), 0.9f);
        Mat("Boca", new Color(0.32f, 0.1f, 0.1f), 0.5f);
        Mat("Labios", new Color(0.72f, 0.42f, 0.4f), 0.45f);
        // Ropa (texturas de tela de Poly Haven con proyección triplanar)
        TexMat("PoloAzul", "waffle_pique_cotton", 0.12f, new Color(0.17f, 0.26f, 0.5f), 0.1f, 0.8f);
        TexMat("PoloBlanco", "waffle_pique_cotton", 0.12f, new Color(0.96f, 0.96f, 0.94f), 0.1f, 0.8f);
        TexMat("PoloVerde", "waffle_pique_cotton", 0.12f, new Color(0.14f, 0.4f, 0.25f), 0.1f, 0.8f);
        TexMat("PoloRojo", "waffle_pique_cotton", 0.12f, new Color(0.72f, 0.19f, 0.17f), 0.1f, 0.8f);
        TexMat("PoloRosa", "waffle_pique_cotton", 0.12f, new Color(0.88f, 0.58f, 0.62f), 0.1f, 0.8f);
        TexMat("Camisa", "rough_linen", 0.25f, new Color(0.97f, 0.97f, 0.96f), 0.12f, 0.6f);
        TexMat("Chinos", "rough_linen", 0.3f, new Color(0.76f, 0.68f, 0.53f), 0.1f, 0.7f);
        TexMat("PantalonNegro", "rough_linen", 0.3f, new Color(0.13f, 0.13f, 0.14f), 0.12f, 0.7f);
        TexMat("PantalonGris", "rough_linen", 0.3f, new Color(0.38f, 0.39f, 0.41f), 0.12f, 0.7f);
        TexMat("Vaquero", "denim_fabric", 0.35f, Color.white, 0.1f);
        TexMat("Delantal", "rough_linen", 0.3f, new Color(0.13f, 0.22f, 0.16f), 0.1f, 0.7f);
        TexMat("Chaleco", "rough_linen", 0.25f, new Color(0.09f, 0.09f, 0.1f), 0.2f, 0.6f);
        TexMat("Cuero", "brown_leather", 0.4f, new Color(0.62f, 0.45f, 0.33f), 0.5f);
        TexMat("CueroNegro", "brown_leather", 0.4f, new Color(0.2f, 0.18f, 0.17f), 0.55f);
        TexMat("Pano", "terry_cloth", 0.2f, new Color(0.95f, 0.95f, 0.92f), 0.05f);
        TexMat("Marmol", "marble_01", 1.4f, Color.white, 0.8f, 0.4f);
        // Bar
        Mat("Cromo", new Color(0.86f, 0.87f, 0.89f), 0.92f, 1f);
        Mat("Porcelana", new Color(0.97f, 0.97f, 0.95f), 0.85f);
        Mat("Cafe", new Color(0.16f, 0.09f, 0.05f), 0.92f);
        Mat("Espuma", new Color(0.97f, 0.94f, 0.86f), 0.3f);
        Mat("Pizarra", new Color(0.1f, 0.12f, 0.11f), 0.05f);
        Mat("PantallaApagada", new Color(0.02f, 0.02f, 0.025f), 0.95f);
        Mat("TapaAzul", new Color(0.1f, 0.3f, 0.8f), 0.5f);
        Mat("Etiqueta", new Color(0.92f, 0.88f, 0.75f), 0.2f);
        Mat("MarcoCuadro", new Color(0.28f, 0.2f, 0.12f), 0.5f);
        Transparent("VidrioVerde", new Color(0.18f, 0.42f, 0.22f, 0.7f), 0.95f);
        Transparent("VidrioAmbar", new Color(0.5f, 0.28f, 0.08f, 0.7f), 0.95f);
        Transparent("VidrioClaro", new Color(0.9f, 0.95f, 0.97f, 0.22f), 0.97f);
        Transparent("Cerveza", new Color(0.88f, 0.56f, 0.1f, 0.88f), 0.9f);
        Transparent("AguaBotella", new Color(0.72f, 0.86f, 0.95f, 0.3f), 0.97f);
        Transparent("ChorroAgua", new Color(0.8f, 0.9f, 1f, 0.45f), 0.97f);
        Emissive("PilotoVerde", new Color(0.2f, 1f, 0.3f), new Color(0.2f, 1f, 0.3f) * 1.5f);
        Emissive("Bombilla", new Color(1f, 0.9f, 0.7f), new Color(1f, 0.82f, 0.55f) * 2.5f);
        var tv = new Material(Shader.Find("Unlit/Texture")) { name = "PantallaTV" };
        SaveMat(tv);
    }

    // ---------------------------------------------------------------
    //  Mallas del cuerpo
    // ---------------------------------------------------------------
    static Mesh PelvisMesh(bool f) { float w = f ? 0.018f : 0f; return Lathe(f ? "Pelvis_M" : "Pelvis_H", new[] { R(-0.15f, 0f), E(-0.14f, 0.09f + w, 0.07f), E(-0.09f, 0.155f + w, 0.105f), E(-0.02f, 0.168f + w, 0.112f, -0.005f), E(0.05f, 0.16f + w * 0.6f, 0.106f), E(0.1f, 0.152f, 0.1f) }); }

    static Mesh LowerTorsoMesh(bool f) => f
        ? Lathe("TorsoBajo_M", new[] { E(-0.01f, 0.152f, 0.1f), E(0.09f, 0.133f, 0.09f), E(0.19f, 0.148f, 0.098f, 0.004f), E(0.27f, 0.162f, 0.108f, 0.008f) })
        : Lathe("TorsoBajo_H", new[] { E(-0.01f, 0.152f, 0.1f), E(0.1f, 0.152f, 0.1f, 0.004f), E(0.2f, 0.168f, 0.11f, 0.008f), E(0.27f, 0.18f, 0.115f, 0.01f) });

    static Mesh UpperTorsoMesh(bool f) => f
        ? Lathe("TorsoAlto_M", new[] { E(-0.02f, 0.162f, 0.108f, 0.008f), E(0.06f, 0.168f, 0.125f, 0.022f), E(0.12f, 0.172f, 0.125f, 0.02f), E(0.18f, 0.172f, 0.1f, 0.002f), E(0.22f, 0.125f, 0.078f), E(0.24f, 0.06f, 0.052f), R(0.248f, 0f) })
        : Lathe("TorsoAlto_H", new[] { E(-0.02f, 0.18f, 0.115f, 0.01f), E(0.08f, 0.192f, 0.122f, 0.015f), E(0.16f, 0.2f, 0.115f, 0.01f), E(0.21f, 0.19f, 0.1f), E(0.245f, 0.13f, 0.08f), E(0.26f, 0.065f, 0.056f), R(0.268f, 0f) });

    static Mesh NeckMesh() => Lathe("Cuello", new[] { E(-0.03f, 0.056f, 0.052f), E(0.05f, 0.05f, 0.048f), E(0.11f, 0.05f, 0.05f, 0.005f), R(0.12f, 0f) }, 14);

    static Mesh CollarMesh(bool f) => Lathe(f ? "Cuello_Polo_M" : "Cuello_Polo_H", new[] { E(-0.015f, f ? 0.068f : 0.075f, 0.066f), E(0.035f, 0.064f, 0.062f, 0.004f) }, 18, true);

    static Mesh HeadMesh() => Lathe("Cabeza", new[]
    {
        R(-0.028f, 0f, 0.035f), E(-0.022f, 0.028f, 0.026f, 0.033f), E(0.0f, 0.048f, 0.05f, 0.022f), E(0.03f, 0.061f, 0.074f, 0.012f),
        E(0.07f, 0.069f, 0.089f, 0.005f), E(0.11f, 0.074f, 0.097f), E(0.15f, 0.077f, 0.1f, -0.003f), E(0.19f, 0.073f, 0.095f, -0.006f),
        E(0.22f, 0.057f, 0.076f, -0.008f), E(0.24f, 0.032f, 0.042f, -0.008f), R(0.25f, 0f, -0.008f)
    }, 24);

    static Mesh UpperArmMesh() => Lathe("Brazo", new[] { R(0.035f, 0f), R(0.025f, 0.042f), R(0f, 0.05f), E(-0.12f, 0.045f, 0.047f), R(-0.26f, 0.038f), R(-0.3f, 0.03f), R(-0.31f, 0f) }, 14);
    static Mesh SleeveMesh() => Lathe("Manga_Corta", new[] { R(0.045f, 0f), R(0.036f, 0.05f), R(0f, 0.06f), R(-0.15f, 0.054f) }, 16, true);
    static Mesh ForearmMesh() => Lathe("Antebrazo", new[] { R(0.02f, 0.03f), E(-0.04f, 0.041f, 0.038f), E(-0.19f, 0.031f, 0.027f), E(-0.245f, 0.025f, 0.02f), R(-0.255f, 0f) }, 14);
    static Mesh ThighMesh() => Lathe("Muslo", new[] { R(0.07f, 0f), E(0.045f, 0.075f, 0.08f), E(0f, 0.085f, 0.09f), E(-0.2f, 0.07f, 0.075f, 0.005f), E(-0.4f, 0.054f, 0.058f), E(-0.44f, 0.05f, 0.054f), R(-0.46f, 0f) }, 16);
    static Mesh ShinMesh() => Lathe("Pierna", new[] { E(0.03f, 0.05f, 0.054f), E(-0.1f, 0.05f, 0.058f, -0.008f), E(-0.25f, 0.04f, 0.044f, -0.003f), E(-0.4f, 0.034f, 0.036f), R(-0.42f, 0f) }, 16);
    static Mesh ShoeMesh() => Lathe("Zapato", new[] { R(-0.13f, 0f), E(-0.12f, 0.035f, 0.03f), E(-0.06f, 0.05f, 0.045f), E(0.04f, 0.052f, 0.045f), E(0.1f, 0.045f, 0.038f), E(0.135f, 0.02f, 0.02f), R(0.14f, 0f) }, 14);

    // ---------------------------------------------------------------
    //  Personaje completo
    // ---------------------------------------------------------------
    static GameObject Human(HumanSpec s)
    {
        bool f = s.female;
        var root = Empty(s.name, null, Vector3.zero);
        var body = Empty("Cuerpo", root.transform, Vector3.zero);
        body.transform.localScale = Vector3.one * s.height;

        // Caderas
        var hips = Empty("Caderas", body.transform, new Vector3(0, 0.96f, 0));
        MeshPart("Pelvis", hips.transform, Vector3.zero, PelvisMesh(f), s.pants);
        Prim(PrimitiveType.Cylinder, "Cinturon", hips.transform, new Vector3(0, 0.085f, 0.0f), new Vector3(0.31f + (f ? 0.01f : 0f), 0.014f, 0.205f), "CueroNegro", false);
        if (s.apron)
        {
            Box("Delantal", hips.transform, new Vector3(0, -0.2f, 0.118f), new Vector3(0.32f, 0.56f, 0.012f), "Delantal", false, new Vector3(-4f, 0, 0));
            Box("Bolsillo", hips.transform, new Vector3(0, -0.08f, 0.127f), new Vector3(0.2f, 0.1f, 0.006f), "Delantal", false, new Vector3(-4f, 0, 0));
        }

        // Piernas
        Transform[] thighs = new Transform[2], knees = new Transform[2];
        for (int k = 0; k < 2; k++)
        {
            float side = k == 0 ? -1f : 1f;
            var thigh = Empty(k == 0 ? "Muslo_I" : "Muslo_D", hips.transform, new Vector3(side * (f ? 0.088f : 0.09f), -0.05f, 0));
            MeshPart("Muslo", thigh.transform, Vector3.zero, ThighMesh(), s.pants);
            var knee = Empty(k == 0 ? "Rodilla_I" : "Rodilla_D", thigh.transform, new Vector3(0, -0.43f, 0));
            MeshPart("Pierna", knee.transform, Vector3.zero, ShinMesh(), s.pants);
            MeshPart("Zapato", knee.transform, new Vector3(0, -0.445f, 0.045f), ShoeMesh(), s.shoes, new Vector3(1.05f, 0.8f, 1f), new Vector3(90f, 0, 0));
            Box("Suela", knee.transform, new Vector3(0, -0.478f, 0.045f), new Vector3(0.095f, 0.018f, 0.27f), "Negro", false);
            thighs[k] = thigh.transform;
            knees[k] = knee.transform;
        }

        // Tronco
        var spine = Empty("Columna", hips.transform, new Vector3(0, 0.09f, 0));
        string torsoMat = s.vest ? "Chaleco" : s.shirt;
        MeshPart("TorsoBajo", spine.transform, Vector3.zero, LowerTorsoMesh(f), torsoMat);
        var chest = Empty("Pecho", spine.transform, new Vector3(0, 0.26f, 0));
        MeshPart("TorsoAlto", chest.transform, Vector3.zero, UpperTorsoMesh(f), torsoMat);
        if (s.vest)
        {
            // Camisa blanca que asoma por el escote del chaleco
            Box("Pechera", chest.transform, new Vector3(0, 0.15f, 0.098f), new Vector3(0.07f, 0.16f, 0.01f), s.shirt, false, new Vector3(-12f, 0, 0));
            for (int b = 0; b < 3; b++)
                Prim(PrimitiveType.Sphere, "Boton_" + b, chest.transform, new Vector3(0, -0.05f + b * 0.07f, 0.118f + b * 0.002f), Vector3.one * 0.012f, "Metal", false);
        }
        else
        {
            for (int b = 0; b < 2; b++)
                Prim(PrimitiveType.Sphere, "Boton_" + b, chest.transform, new Vector3(0, 0.17f + b * 0.03f, f ? 0.1f : 0.103f), Vector3.one * 0.009f, "BlancoBrillo", false);
        }
        MeshPart("Cuello_Polo", chest.transform, new Vector3(0, 0.235f, 0.004f), CollarMesh(f), s.vest || s.longSleeves ? "Camisa" : s.shirt);
        if (s.nameTag)
            Box("Placa", chest.transform, new Vector3(0.085f, 0.12f, f ? 0.142f : 0.124f), new Vector3(0.065f, 0.02f, 0.004f), "Oro", false, new Vector3(-10f, 0, 0));
        if (s.apron && !s.vest)
            Box("Peto", chest.transform, new Vector3(0, 0.02f, f ? 0.118f : 0.12f), new Vector3(0.24f, 0.2f, 0.01f), "Delantal", false);

        // Brazos
        Transform[] shoulders = new Transform[2], elbows = new Transform[2];
        float sh = f ? 0.168f : 0.19f;
        for (int k = 0; k < 2; k++)
        {
            float side = k == 0 ? -1f : 1f;
            var shoulder = Empty(k == 0 ? "Hombro_I" : "Hombro_D", chest.transform, new Vector3(side * sh, 0.2f, 0));
            MeshPart("Brazo", shoulder.transform, Vector3.zero, UpperArmMesh(), s.longSleeves ? "Camisa" : s.skin, f ? new Vector3(0.9f, 1f, 0.9f) : Vector3.one);
            if (!s.longSleeves) MeshPart("Manga", shoulder.transform, Vector3.zero, SleeveMesh(), s.shirt, f ? new Vector3(0.9f, 1f, 0.9f) : Vector3.one);
            var elbow = Empty(k == 0 ? "Codo_I" : "Codo_D", shoulder.transform, new Vector3(0, -0.29f, 0));
            MeshPart("Antebrazo", elbow.transform, Vector3.zero, ForearmMesh(), s.longSleeves ? "Camisa" : s.skin, f ? new Vector3(0.88f, 1f, 0.88f) : Vector3.one);
            if (s.longSleeves) Prim(PrimitiveType.Sphere, "Muneca", elbow.transform, new Vector3(0, -0.245f, 0), new Vector3(0.042f, 0.03f, 0.036f), s.skin, false);
            // Mano: palma aplanada (mira hacia el cuerpo) + pulgar
            var hand = Empty("Mano", elbow.transform, new Vector3(0, -0.255f, 0));
            Prim(PrimitiveType.Sphere, "Palma", hand.transform, new Vector3(0, -0.045f, 0.004f), new Vector3(0.028f, 0.095f, 0.058f), s.skin, false);
            Prim(PrimitiveType.Capsule, "Dedos", hand.transform, new Vector3(0, -0.095f, 0.006f), new Vector3(0.024f, 0.032f, 0.05f), s.skin, false);
            Prim(PrimitiveType.Capsule, "Pulgar", hand.transform, new Vector3(-side * 0.012f, -0.035f, 0.032f), new Vector3(0.018f, 0.03f, 0.018f), s.skin, false, new Vector3(30f, 0, side * 20f));
            if (k == 1 && s.handProp == "Paño")
                Box("Pano", hand.transform, new Vector3(0, -0.09f, 0.02f), new Vector3(0.05f, 0.14f, 0.09f), "Pano", false, new Vector3(0, 0, 10f));
            if (k == 0 && s.handProp == "Paño")
            {
                MeshPart("Vaso", hand.transform, new Vector3(0.035f, -0.1f, 0.03f), GlassMesh(), "VidrioClaro", Vector3.one * 0.8f);
            }
            if (k == 0 && s.handProp == "Palo")
            {
                Prim(PrimitiveType.Cylinder, "Varilla", hand.transform, new Vector3(0, -0.5f, 0.02f), new Vector3(0.016f, 0.48f, 0.016f), "Cromo", false);
                Prim(PrimitiveType.Cylinder, "Grip", hand.transform, new Vector3(0, -0.06f, 0.02f), new Vector3(0.026f, 0.1f, 0.026f), "Negro", false);
                Box("Cabeza_Palo", hand.transform, new Vector3(0, -0.98f, 0.07f), new Vector3(0.03f, 0.04f, 0.11f), "Cromo", false);
            }
            shoulders[k] = shoulder.transform;
            elbows[k] = elbow.transform;
        }

        // Cuello y cabeza
        var neck = Empty("Cuello", chest.transform, new Vector3(0, 0.232f, 0.004f));
        MeshPart("Cuello", neck.transform, Vector3.zero, NeckMesh(), s.skin);
        var head = Empty("Cabeza", neck.transform, new Vector3(0, 0.09f, 0.006f));
        MeshPart("Craneo", head.transform, Vector3.zero, HeadMesh(), s.skin, f ? new Vector3(0.95f, 0.97f, 0.96f) : Vector3.one);
        Face(head.transform, s, out Transform lidL, out Transform lidR, out Transform mouth, out Transform browL, out Transform browR);
        HairFor(head.transform, s);

        // Componentes
        CapsuleCollider cc = root.AddComponent<CapsuleCollider>();
        bool sit = s.mode == NpcAnimator.Mode.Sit;
        cc.center = sit ? new Vector3(0, 0.68f, 0.1f) : new Vector3(0, 0.9f, 0);
        cc.height = sit ? 1.36f : 1.82f;
        cc.radius = 0.27f;

        NpcAnimator anim = root.AddComponent<NpcAnimator>();
        anim.mode = s.mode;
        anim.hips = hips.transform; anim.spine = spine.transform; anim.chest = chest.transform;
        anim.neck = neck.transform; anim.head = head.transform;
        anim.shoulderL = shoulders[0]; anim.shoulderR = shoulders[1];
        anim.elbowL = elbows[0]; anim.elbowR = elbows[1];
        anim.thighL = thighs[0]; anim.thighR = thighs[1];
        anim.kneeL = knees[0]; anim.kneeR = knees[1];
        anim.eyelidL = lidL; anim.eyelidR = lidR; anim.mouth = mouth;
        anim.browL = browL; anim.browR = browR;

        NpcDialogue npc = s.receptionist ? root.AddComponent<ReceptionistNpc>() : root.AddComponent<NpcDialogue>();
        npc.body = body.transform;
        npc.animator = anim;
        npc.seated = sit;
        anim.SnapPose();
        return root;
    }

    static void Face(Transform head, HumanSpec s, out Transform lidL, out Transform lidR, out Transform mouth, out Transform browL, out Transform browR)
    {
        lidL = lidR = browL = browR = null;
        for (int k = 0; k < 2; k++)
        {
            float x = (k == 0 ? -1f : 1f) * 0.033f;
            Prim(PrimitiveType.Sphere, "Ojo", head, new Vector3(x, 0.125f, 0.082f), Vector3.one * 0.025f, "OjoBlanco", false);
            Prim(PrimitiveType.Sphere, "Iris", head, new Vector3(x, 0.125f, 0.0915f), new Vector3(0.0125f, 0.0125f, 0.006f), s.iris, false);
            Prim(PrimitiveType.Sphere, "Pupila", head, new Vector3(x, 0.125f, 0.0942f), new Vector3(0.006f, 0.006f, 0.002f), "Negro", false);
            // Párpado: pivote en la parte de arriba del ojo; NpcAnimator escala su Y (0,18 abierto → 1 cerrado)
            var lid = Empty(k == 0 ? "Parpado_I" : "Parpado_D", head, new Vector3(x, 0.1395f, 0.083f));
            Prim(PrimitiveType.Sphere, "Piel", lid.transform, new Vector3(0, -0.0145f, 0f), new Vector3(0.03f, 0.029f, 0.031f), s.skin, false);
            lid.transform.localScale = new Vector3(1f, 0.18f, 1f);
            var brow = Box(k == 0 ? "Ceja_I" : "Ceja_D", head, new Vector3(x * 1.05f, 0.149f, 0.094f), new Vector3(0.032f, s.female ? 0.005f : 0.007f, 0.008f), s.hair == Hair.Bald ? "PeloCanoso" : s.hairMat, false, new Vector3(0, 0, (k == 0 ? -1f : 1f) * -8f));
            if (k == 0) { lidL = lid.transform; browL = brow.transform; } else { lidR = lid.transform; browR = brow.transform; }
        }
        // Nariz
        Prim(PrimitiveType.Sphere, "Nariz", head, new Vector3(0, 0.104f, 0.098f), new Vector3(0.02f, 0.042f, 0.028f), s.skin, false, new Vector3(-18f, 0, 0));
        Prim(PrimitiveType.Sphere, "Punta_Nariz", head, new Vector3(0, 0.087f, 0.106f), new Vector3(0.024f, 0.019f, 0.022f), s.skin, false);
        // Orejas
        for (int k = 0; k < 2; k++)
            Prim(PrimitiveType.Sphere, "Oreja", head, new Vector3((k == 0 ? -1f : 1f) * 0.076f, 0.118f, -0.004f), new Vector3(0.016f, 0.046f, 0.03f), s.skin, false);
        // Boca y labios
        Box("Labios", head, new Vector3(0, 0.067f, 0.089f), new Vector3(0.044f, 0.013f, 0.012f), "Labios", false);
        mouth = Box("Boca", head, new Vector3(0, 0.067f, 0.0955f), new Vector3(0.036f, 0.007f, 0.004f), "Boca", false).transform;
        if (s.mustache)
            Box("Bigote", head, new Vector3(0, 0.08f, 0.099f), new Vector3(0.05f, 0.011f, 0.012f), s.hairMat, false);
    }

    static void HairFor(Transform head, HumanSpec s)
    {
        string m = s.hairMat;
        switch (s.hair)
        {
            case Hair.Bald:
                Prim(PrimitiveType.Sphere, "Pelo_Nuca", head, new Vector3(0, 0.12f, -0.035f), new Vector3(0.158f, 0.1f, 0.15f), m, false);
                break;
            case Hair.Cap:
                Prim(PrimitiveType.Sphere, "Pelo_Nuca", head, new Vector3(0, 0.13f, -0.035f), new Vector3(0.158f, 0.12f, 0.155f), m, false);
                Prim(PrimitiveType.Sphere, "Gorra", head, new Vector3(0, 0.188f, -0.004f), new Vector3(0.168f, 0.13f, 0.205f), s.capMat, false);
                Box("Visera", head, new Vector3(0, 0.178f, 0.115f), new Vector3(0.14f, 0.008f, 0.09f), s.capMat, false, new Vector3(-12f, 0, 0));
                Prim(PrimitiveType.Sphere, "Boton_Gorra", head, new Vector3(0, 0.252f, -0.004f), Vector3.one * 0.014f, s.capMat, false);
                break;
            default:
                Prim(PrimitiveType.Sphere, "Pelo", head, new Vector3(0, 0.178f, -0.012f), new Vector3(0.163f, 0.15f, 0.2f), m, false);
                Prim(PrimitiveType.Sphere, "Pelo_Nuca", head, new Vector3(0, 0.13f, -0.038f), new Vector3(0.158f, 0.13f, 0.15f), m, false);
                if (s.female)
                {
                    // Flequillo lateral y melena corta a los lados
                    Prim(PrimitiveType.Sphere, "Flequillo", head, new Vector3(0.022f, 0.205f, 0.07f), new Vector3(0.12f, 0.05f, 0.06f), m, false, new Vector3(0, 0, -12f));
                    for (int k = 0; k < 2; k++)
                        Prim(PrimitiveType.Sphere, "Lado", head, new Vector3((k == 0 ? -1f : 1f) * 0.07f, 0.14f, -0.02f), new Vector3(0.03f, 0.11f, 0.1f), m, false);
                }
                if (s.hair == Hair.Bun)
                    Prim(PrimitiveType.Sphere, "Mono", head, new Vector3(0, 0.19f, -0.105f), Vector3.one * 0.075f, m, false);
                if (s.hair == Hair.Ponytail)
                {
                    Prim(PrimitiveType.Sphere, "Goma", head, new Vector3(0, 0.17f, -0.1f), Vector3.one * 0.03f, "Negro", false);
                    Prim(PrimitiveType.Capsule, "Coleta", head, new Vector3(0, 0.09f, -0.12f), new Vector3(0.045f, 0.08f, 0.04f), m, false, new Vector3(18f, 0, 0));
                }
                break;
        }
    }

    // ---------------------------------------------------------------
    //  Prefabs de personajes
    // ---------------------------------------------------------------
    static void CreateCharacters()
    {
        SavePrefab(Human(new HumanSpec
        {
            name = "NPC_Recepcionista", female = true, skin = "PielClara", hairMat = "PeloCastano", iris = "IrisVerde",
            shirt = "PoloAzul", pants = "PantalonGris", shoes = "CueroNegro", hair = Hair.Bun, nameTag = true, receptionist = true
        }), "Juego");
        SavePrefab(Human(new HumanSpec
        {
            name = "NPC_Camarero", skin = "Piel", hairMat = "PeloCanoso", shirt = "Camisa", pants = "PantalonNegro", shoes = "CueroNegro",
            longSleeves = true, vest = true, apron = true, mustache = true, mode = NpcAnimator.Mode.Bartender, handProp = "Paño", height = 1.0f
        }), "Juego");
        SavePrefab(Human(new HumanSpec
        {
            name = "NPC_Camarera", female = true, skin = "PielMedia", hairMat = "PeloNegro", iris = "IrisMarron",
            shirt = "PoloVerde", pants = "Vaquero", shoes = "Cuero", hair = Hair.Ponytail, apron = true, mode = NpcAnimator.Mode.Bartender, handProp = "Paño", height = 0.96f
        }), "Juego");
        SavePrefab(Human(new HumanSpec
        {
            name = "NPC_Cliente_A", skin = "PielOscura", hairMat = "PeloNegro", iris = "IrisMarron",
            shirt = "PoloBlanco", pants = "Chinos", shoes = "Cuero", hair = Hair.Cap, capMat = "VerdeClub", mode = NpcAnimator.Mode.Sit
        }), "Juego");
        SavePrefab(Human(new HumanSpec
        {
            name = "NPC_Cliente_B", female = true, skin = "PielClara", hairMat = "PeloRubio", iris = "IrisAzul",
            shirt = "PoloRosa", pants = "Vaquero", shoes = "Cuero", hair = Hair.Short, mode = NpcAnimator.Mode.Sit, height = 0.95f
        }), "Juego");
        SavePrefab(Human(new HumanSpec
        {
            name = "NPC_Golfista", skin = "PielMedia", hairMat = "PeloCanoso", iris = "IrisAzul",
            shirt = "PoloRojo", pants = "Chinos", shoes = "Cuero", hair = Hair.Cap, capMat = "Blanco", mode = NpcAnimator.Mode.Golfer, handProp = "Palo"
        }), "Juego");
    }
}
