using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>
/// Todo lo que hace que el campo se vea más real:
///  - texturas PBR de Poly Haven (CC0) en materiales triplanares,
///  - capas del terreno con esas texturas teñidas por zona y hierba en el rough,
///  - cielo panorámico con luz ambiente y reflejos calculados a partir de él,
///  - árboles procedurales (tronco con ramas + copa de tarjetas de hojas) generados por nosotros.
/// </summary>
public static partial class GolfCourseBuilder
{
    const string PolyHaven = "Assets/ThirdParty/PolyHaven";
    const string SkyTexture = PolyHaven + "/HDRI/kloofendal_48d_partly_cloudy_puresky_4k.jpg";

    // Dirección hacia el sol en el HDRI (calculada buscando el píxel más brillante: 48° de altura, sureste)
    static readonly Vector3 SunDirection = new Vector3(0.554f, 0.743f, -0.375f).normalized;

    // =====================================================================
    //  Importación de las texturas de terceros
    // =====================================================================
    static void ConfigureThirdPartyTextures()
    {
        if (!AssetDatabase.IsValidFolder(PolyHaven))
        {
            Debug.LogWarning("[GolfCourseBuilder] Faltan las texturas: ejecuta Documentacion/descargar_texturas.py");
            return;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PolyHaven }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            bool sky = path == SkyTexture;
            bool normal = path.Contains("_nor_gl_");
            bool changed = false;

            void Set<T>(T current, T wanted, System.Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(current, wanted)) return;
                apply(wanted);
                changed = true;
            }

            Set(imp.textureType, normal ? TextureImporterType.NormalMap : TextureImporterType.Default, v => imp.textureType = v);
            Set(imp.maxTextureSize, sky ? 4096 : 1024, v => imp.maxTextureSize = v);
            Set(imp.crunchedCompression, true, v => imp.crunchedCompression = v);
            Set(imp.compressionQuality, 60, v => imp.compressionQuality = v);
            Set(imp.textureCompression, TextureImporterCompression.Compressed, v => imp.textureCompression = v);
            Set(imp.anisoLevel, sky ? 0 : 8, v => imp.anisoLevel = v);
            if (sky)
            {
                // Panorámico: sin mipmaps (si no, sale una costura) y sin repetir en vertical
                Set(imp.mipmapEnabled, false, v => imp.mipmapEnabled = v);
                Set(imp.wrapModeU, TextureWrapMode.Repeat, v => imp.wrapModeU = v);
                Set(imp.wrapModeV, TextureWrapMode.Clamp, v => imp.wrapModeV = v);
            }
            if (changed) imp.SaveAndReimport();
        }
    }

    static Texture2D PH(string asset, string map) =>
        AssetDatabase.LoadAssetAtPath<Texture2D>($"{PolyHaven}/{asset}/{asset}_{map}_1k.jpg");

    /// <summary>Material triplanar con textura de Poly Haven. tile = metros que ocupa una repetición.</summary>
    static Material TexMat(string name, string asset, float tile, Color tint, float smooth, float normalScale = 1f)
        => TexMat(name, PH(asset, "diff"), PH(asset, "nor_gl"), tile, tint, smooth, normalScale);

    static Material TexMat(string name, Texture2D albedo, Texture2D normal, float tile, Color tint, float smooth, float normalScale = 1f)
    {
        Shader sh = Shader.Find("GolfClub/Triplanar");
        if (sh == null || albedo == null) return Mat(name, tint, smooth);   // por si faltan las texturas
        var m = new Material(sh) { name = name, enableInstancing = true };
        m.SetColor("_Color", tint);
        m.SetTexture("_MainTex", albedo);
        if (normal != null) m.SetTexture("_BumpMap", normal);
        m.SetFloat("_BumpScale", normalScale);
        m.SetFloat("_TileSize", tile);
        m.SetFloat("_Glossiness", smooth);
        return SaveMat(m);
    }

    // =====================================================================
    //  Texturas del terreno: misma foto de césped, teñida según la zona
    // =====================================================================
    /// <summary>
    /// Conserva el detalle (luminancia) de la textura original y le pone el color de la zona.
    /// keep = cuánto del color original se mantiene (0 = todo el color nuevo).
    /// </summary>
    static Texture2D TintedTexture(string asset, string outName, Color target, float keep, float contrast = 1f)
    {
        string src = $"{PolyHaven}/{asset}/{asset}_diff_1k.jpg";
        if (!File.Exists(src)) return null;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(src));
        Color[] px = tex.GetPixels();
        float mean = 0f;
        foreach (Color c in px) mean += c.grayscale;
        mean /= px.Length;
        for (int i = 0; i < px.Length; i++)
        {
            Color c = px[i];
            float k = Mathf.Pow(c.grayscale / mean, contrast);
            Color tinted = target * k;
            Color orig = c * (target.grayscale / mean);
            Color o = Color.Lerp(tinted, orig, keep);
            o.a = 1f;
            px[i] = o;
        }
        tex.SetPixels(px);
        tex.Apply();
        string path = $"{ArtRoot}/Terreno/{outName}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.maxTextureSize = 1024;
        imp.crunchedCompression = true;
        imp.compressionQuality = 60;
        imp.anisoLevel = 8;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static TerrainLayer PhotoLayer(string name, Texture2D diffuse, Texture2D normal, float tile, float normalScale = 1f)
    {
        var layer = new TerrainLayer
        {
            name = name,
            diffuseTexture = diffuse,
            normalMapTexture = normal,
            normalScale = normalScale,
            tileSize = new Vector2(tile, tile),
            smoothness = 0f,
            metallic = 0f
        };
        AssetDatabase.CreateAsset(layer, $"{ArtRoot}/Terreno/{name}.terrainlayer");
        return layer;
    }

    static TerrainLayer[] RealisticTerrainLayers()
    {
        Texture2D grassN = PH("leafy_grass", "nor_gl"), sandN = PH("sand_01", "nor_gl"), pathN = PH("sandy_gravel_02", "nor_gl");
        if (grassN == null) return null;
        return new[]
        {
            PhotoLayer("Rough", TintedTexture("leafy_grass", "Cesped_Rough", new Color(0.25f, 0.33f, 0.14f), 0.3f, 1.15f), grassN, 3f),
            PhotoLayer("CalleA", TintedTexture("leafy_grass", "Cesped_CalleA", new Color(0.3f, 0.44f, 0.17f), 0.12f, 0.8f), grassN, 2.5f, 0.6f),
            PhotoLayer("CalleB", TintedTexture("leafy_grass", "Cesped_CalleB", new Color(0.26f, 0.39f, 0.15f), 0.12f, 0.8f), grassN, 2.5f, 0.6f),
            PhotoLayer("Green", TintedTexture("leafy_grass", "Cesped_Green", new Color(0.28f, 0.46f, 0.18f), 0.05f, 0.5f), grassN, 1.4f, 0.3f),
            PhotoLayer("Antegreen", TintedTexture("leafy_grass", "Cesped_Antegreen", new Color(0.28f, 0.42f, 0.17f), 0.08f, 0.65f), grassN, 1.8f, 0.45f),
            PhotoLayer("Arena", TintedTexture("sand_01", "Arena_Bunker", new Color(0.86f, 0.79f, 0.64f), 0.35f, 0.9f), sandN, 2.5f),
            PhotoLayer("Camino", TintedTexture("sandy_gravel_02", "Albero", new Color(0.78f, 0.67f, 0.5f), 0.4f), pathN, 2f),
            PhotoLayer("Barro", TintedTexture("sand_01", "Barro_Orilla", new Color(0.36f, 0.3f, 0.21f), 0.25f), sandN, 3f),
        };
    }

    // =====================================================================
    //  Hierba (detalle del terreno) en el rough
    // =====================================================================
    static void PlantGrass(TerrainData data)
    {
        Texture2D blades = GrassBladesTexture();
        data.detailPrototypes = new[]
        {
            new DetailPrototype
            {
                prototypeTexture = blades,
                renderMode = DetailRenderMode.Grass,
                minWidth = 0.35f, maxWidth = 0.6f,
                minHeight = 0.16f, maxHeight = 0.34f,
                noiseSpread = 0.35f,
                healthyColor = new Color(0.62f, 0.74f, 0.4f),
                dryColor = new Color(0.72f, 0.68f, 0.42f),
                useInstancing = false
            }
        };
        data.wavingGrassAmount = 0.25f;
        data.wavingGrassSpeed = 0.35f;
        data.wavingGrassStrength = 0.35f;
        data.wavingGrassTint = new Color(0.9f, 0.92f, 0.8f);
        data.RefreshPrototypes();

        int res = data.detailResolution;
        var map = new int[res, res];
        Vector3 pos = CourseLayout.TerrainPos, size = CourseLayout.TerrainSize;
        var club = new Rect(-15f, -44f, 30f, 32f);
        var cabin = new Rect(-18.5f, 12.5f, 13f, 13f);
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float x = pos.x + (i + 0.5f) / res * size.x;
                float z = pos.z + (j + 0.5f) / res * size.z;
                if (PaintLayer(x, z) != LRough) continue;
                if (club.Contains(new Vector2(x, z)) || cabin.Contains(new Vector2(x, z))) continue;
                // Cerca de calles y greens el rough está más corto: menos hierba alta
                float n = Mathf.PerlinNoise(x * 0.25f + 7f, z * 0.25f + 3f);
                map[j, i] = n > 0.62f ? 4 : n > 0.4f ? 3 : 2;
            }
        data.SetDetailLayer(0, 0, 0, map);
    }

    static Texture2D GrassBladesTexture()
    {
        const int size = 256;
        var rnd = new System.Random(77);
        float R() => (float)rnd.NextDouble();
        var px = new Color[size * size];
        var baseCol = new Color(0.32f, 0.45f, 0.18f, 0f);
        for (int i = 0; i < px.Length; i++) px[i] = baseCol;

        for (int b = 0; b < 46; b++)
        {
            float x0 = 12f + R() * (size - 24f);
            float h = size * (0.45f + R() * 0.53f);
            float w = 3f + R() * 3.5f;
            float bend = (R() - 0.5f) * 60f;
            Color root = new Color(0.2f + R() * 0.06f, 0.3f + R() * 0.08f, 0.1f);
            Color tip = new Color(0.5f + R() * 0.15f, 0.62f + R() * 0.12f, 0.28f + R() * 0.08f);
            for (int y = 0; y < (int)h; y++)
            {
                float t = y / h;
                float cx = x0 + bend * t * t;
                float half = w * (1f - t) * 0.5f + 0.4f;
                for (int x = Mathf.FloorToInt(cx - half - 1); x <= Mathf.CeilToInt(cx + half + 1); x++)
                {
                    if (x < 0 || x >= size) continue;
                    float a = Mathf.Clamp01(half + 0.5f - Mathf.Abs(x - cx));
                    if (a <= 0f) continue;
                    Color c = Color.Lerp(root, tip, t) * (0.9f + 0.2f * ((x - cx) / (half + 0.01f) * 0.5f + 0.5f));
                    int idx = y * size + x;
                    Color d = px[idx];
                    px[idx] = new Color(Mathf.Lerp(d.r, c.r, a), Mathf.Lerp(d.g, c.g, a), Mathf.Lerp(d.b, c.b, a), Mathf.Max(d.a, a));
                }
            }
        }
        return SaveGeneratedTexture("Hierba_Briznas", size, px, false, 0.5f);
    }

    // =====================================================================
    //  Texturas de hojas (generadas: no son de terceros)
    // =====================================================================
    /// <summary>Racimo de hojas pequeñas y ovaladas, como las de la encina.</summary>
    static Texture2D OakLeavesTexture()
    {
        const int size = 512;
        var rnd = new System.Random(11);
        float R() => (float)rnd.NextDouble();
        var px = new Color[size * size];
        Color dark = new Color(0.13f, 0.22f, 0.09f), light = new Color(0.3f, 0.4f, 0.16f);
        Color fill = (dark + light) * 0.5f;
        fill.a = 0f;
        for (int i = 0; i < px.Length; i++) px[i] = fill;

        // Ramitas
        for (int k = 0; k < 9; k++)
        {
            float a = R() * Mathf.PI * 2f;
            Line(px, size, new Vector2(size / 2f, size / 2f), new Vector2(size / 2f + Mathf.Cos(a) * size * 0.4f, size / 2f + Mathf.Sin(a) * size * 0.4f),
                2.2f, new Color(0.28f, 0.2f, 0.13f));
        }
        // Hojas
        for (int k = 0; k < 330; k++)
        {
            float r = Mathf.Sqrt(R()) * size * 0.42f, ang = R() * Mathf.PI * 2f;
            var c = new Vector2(size / 2f + Mathf.Cos(ang) * r, size / 2f + Mathf.Sin(ang) * r);
            float len = size * (0.035f + R() * 0.025f);
            Color col = Color.Lerp(dark, light, R());
            Leaf(px, size, c, len, len * (0.42f + R() * 0.12f), R() * Mathf.PI, col, false);
        }
        return SaveGeneratedTexture("Hojas_Encina", size, px, false, 0.45f);
    }

    /// <summary>Penachos de acículas largas (pino piñonero).</summary>
    static Texture2D PineNeedlesTexture()
    {
        const int size = 512;
        var rnd = new System.Random(23);
        float R() => (float)rnd.NextDouble();
        var px = new Color[size * size];
        Color fill = new Color(0.2f, 0.32f, 0.14f, 0f);
        for (int i = 0; i < px.Length; i++) px[i] = fill;

        for (int k = 0; k < 16; k++)
        {
            float r = Mathf.Sqrt(R()) * size * 0.3f, ang = R() * Mathf.PI * 2f;
            var c = new Vector2(size / 2f + Mathf.Cos(ang) * r, size / 2f + Mathf.Sin(ang) * r);
            Line(px, size, new Vector2(size / 2f, size / 2f), c, 2.5f, new Color(0.3f, 0.22f, 0.14f));
            for (int n = 0; n < 55; n++)
            {
                float a = R() * Mathf.PI * 2f, len = size * (0.08f + R() * 0.07f);
                Color col = Color.Lerp(new Color(0.12f, 0.24f, 0.1f), new Color(0.3f, 0.42f, 0.18f), R());
                Line(px, size, c, c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * len, 1.3f, col);
            }
        }
        return SaveGeneratedTexture("Hojas_Pino", size, px, false, 0.45f);
    }

    /// <summary>Textura opaca y repetible de seto recortado (hojas pequeñas muy juntas).</summary>
    static Texture2D HedgeTexture()
    {
        const int size = 512;
        var rnd = new System.Random(5);
        float R() => (float)rnd.NextDouble();
        var px = new Color[size * size];
        var bg = new Color(0.07f, 0.13f, 0.05f, 1f);
        for (int i = 0; i < px.Length; i++) px[i] = bg;
        for (int k = 0; k < 2600; k++)
        {
            var c = new Vector2(R() * size, R() * size);
            float len = size * (0.022f + R() * 0.014f);
            Color col = Color.Lerp(new Color(0.12f, 0.22f, 0.08f), new Color(0.3f, 0.42f, 0.15f), R());
            Leaf(px, size, c, len, len * 0.5f, R() * Mathf.PI, col, true);
        }
        return SaveGeneratedTexture("Hojas_Seto", size, px, true, 0f);
    }

    static void Leaf(Color[] px, int size, Vector2 c, float len, float wid, float angle, Color col, bool wrap)
    {
        float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
        int ext = Mathf.CeilToInt(len) + 1;
        for (int y = -ext; y <= ext; y++)
            for (int x = -ext; x <= ext; x++)
            {
                float lx = x * ca + y * sa, ly = -x * sa + y * ca;
                float e = (lx * lx) / (len * len) + (ly * ly) / (wid * wid);
                if (e >= 1f) continue;
                float a = Mathf.Clamp01((1f - e) * 5f);
                // Nervio central más claro y un lado más oscuro: da volumen a la hoja
                float shade = 0.8f + 0.35f * (ly / wid * 0.5f + 0.5f);
                if (Mathf.Abs(ly) < wid * 0.1f) shade += 0.15f;
                Color c2 = col * shade;
                int px_ = Mathf.RoundToInt(c.x) + x, py = Mathf.RoundToInt(c.y) + y;
                if (wrap) { px_ = (px_ % size + size) % size; py = (py % size + size) % size; }
                else if (px_ < 0 || py < 0 || px_ >= size || py >= size) continue;
                int idx = py * size + px_;
                Color d = px[idx];
                px[idx] = new Color(Mathf.Lerp(d.r, c2.r, a), Mathf.Lerp(d.g, c2.g, a), Mathf.Lerp(d.b, c2.b, a), Mathf.Max(d.a, a));
            }
    }

    static void Line(Color[] px, int size, Vector2 a, Vector2 b, float width, Color col)
    {
        float len = Vector2.Distance(a, b);
        int steps = Mathf.CeilToInt(len);
        for (int s = 0; s <= steps; s++)
        {
            Vector2 p = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
            float w = width * (1f - 0.6f * s / Mathf.Max(1f, steps));
            for (int y = -2; y <= 2; y++)
                for (int x = -2; x <= 2; x++)
                {
                    int ix = Mathf.RoundToInt(p.x) + x, iy = Mathf.RoundToInt(p.y) + y;
                    if (ix < 0 || iy < 0 || ix >= size || iy >= size) continue;
                    float d = Mathf.Sqrt(x * x + y * y);
                    float al = Mathf.Clamp01(w * 0.5f + 0.5f - d);
                    if (al <= 0f) continue;
                    int idx = iy * size + ix;
                    Color o = px[idx];
                    px[idx] = new Color(Mathf.Lerp(o.r, col.r, al), Mathf.Lerp(o.g, col.g, al), Mathf.Lerp(o.b, col.b, al), Mathf.Max(o.a, al));
                }
        }
    }

    static Texture2D SaveGeneratedTexture(string name, int size, Color[] px, bool repeat, float alphaCutoff)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        string path = $"{ArtRoot}/Texturas/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.alphaIsTransparency = !repeat;
        imp.mipmapEnabled = true;
        if (alphaCutoff > 0f)
        {
            // Sin esto las hojas "desaparecen" de lejos al bajar de mipmap
            imp.mipMapsPreserveCoverage = true;
            imp.alphaTestReferenceValue = alphaCutoff;
        }
        imp.anisoLevel = 4;
        imp.crunchedCompression = true;
        imp.compressionQuality = 70;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // =====================================================================
    //  Árboles procedurales
    // =====================================================================
    class TreeMesh
    {
        public readonly List<Vector3> v = new List<Vector3>();
        public readonly List<Vector3> n = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Color> c = new List<Color>();
        public readonly List<int> wood = new List<int>();
        public readonly List<int> leaves = new List<int>();

        /// <summary>Tubo cónico que sigue una polilínea (tronco o rama).</summary>
        public void Tube(Vector3[] pts, float[] radii, int sides)
        {
            int start = v.Count;
            float along = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 dir = i < pts.Length - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1];
                dir.Normalize();
                Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.95f ? Vector3.right : Vector3.up).normalized;
                Vector3 up = Vector3.Cross(side, dir);
                if (i > 0) along += Vector3.Distance(pts[i], pts[i - 1]);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f;
                    Vector3 radial = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    v.Add(pts[i] + radial * radii[i]);
                    n.Add(radial);
                    uv.Add(new Vector2(s / (float)sides, along / 1.2f));
                    c.Add(new Color(1f, 1f, 1f, 0f));
                }
            }
            int ring = sides + 1;
            for (int i = 0; i < pts.Length - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int a = start + i * ring + s, b = a + ring;
                    wood.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
        }

        /// <summary>Tarjeta de hojas. Las normales salen del centro de la copa: se ilumina como un volumen.</summary>
        public void Card(Vector3 center, float size, Quaternion rot, Vector3 crownCenter, Vector3 crownRadii, Color tint)
        {
            int start = v.Count;
            Vector3 right = rot * Vector3.right * size * 0.5f, up = rot * Vector3.up * size * 0.5f;
            Vector3[] corners = { center - right - up, center + right - up, center + right + up, center - right + up };
            Vector2[] uvs = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            for (int k = 0; k < 4; k++)
            {
                Vector3 rel = corners[k] - crownCenter;
                Vector3 nn = new Vector3(rel.x / crownRadii.x, rel.y / crownRadii.y, rel.z / crownRadii.z).normalized;
                v.Add(corners[k]);
                n.Add((nn + Vector3.up * 0.25f).normalized);
                uv.Add(uvs[k]);
                c.Add(new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(0.4f + rel.magnitude / crownRadii.x)));
            }
            leaves.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
        }

        public Mesh Build(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetColors(c);
            m.subMeshCount = 2;
            m.SetTriangles(wood, 0);
            m.SetTriangles(leaves, 1);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }
    }

    static Vector3 RandomOnSphere(System.Random rnd)
    {
        float z = (float)rnd.NextDouble() * 2f - 1f, a = (float)rnd.NextDouble() * Mathf.PI * 2f;
        float r = Mathf.Sqrt(1f - z * z);
        return new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a));
    }

    /// <summary>Encina: tronco corto que se abre en 3-5 ramas y copa ancha y redondeada.</summary>
    static Mesh OakMesh(int seed, out float trunkHeight)
    {
        var rnd = new System.Random(seed);
        float R() => (float)rnd.NextDouble();
        var t = new TreeMesh();

        float h = 1.7f + R() * 0.6f;
        trunkHeight = h;
        Vector3 lean = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.5f;
        Vector3 top = new Vector3(lean.x, h, lean.z);
        t.Tube(new[] { Vector3.zero, new Vector3(lean.x * 0.2f, 0.35f, lean.z * 0.2f), new Vector3(lean.x * 0.6f, h * 0.6f, lean.z * 0.6f), top },
               new[] { 0.36f, 0.27f, 0.23f, 0.2f }, 9);

        Vector3 crownC = top + Vector3.up * (1.6f + R() * 0.4f);
        Vector3 radii = new Vector3(2.7f + R() * 0.7f, 1.6f + R() * 0.4f, 2.7f + R() * 0.7f);

        int branches = 3 + rnd.Next(3);
        float a0 = R() * 360f;
        for (int b = 0; b < branches; b++)
        {
            float a = (a0 + b * 360f / branches + (R() - 0.5f) * 40f) * Mathf.Deg2Rad;
            Vector3 end = crownC + new Vector3(Mathf.Cos(a) * radii.x * 0.65f, -0.3f + R() * 0.9f, Mathf.Sin(a) * radii.z * 0.65f);
            Vector3 mid = Vector3.Lerp(top, end, 0.45f) + Vector3.up * 0.35f;
            t.Tube(new[] { top - Vector3.up * 0.2f, mid, end }, new[] { 0.15f, 0.1f, 0.04f }, 6);
        }

        int clusters = 70;
        for (int k = 0; k < clusters; k++)
        {
            Vector3 d = RandomOnSphere(rnd);
            if (d.y < -0.55f) d.y = -0.55f + R() * 0.2f;
            float f = 0.55f + 0.45f * Mathf.Sqrt(R());
            Vector3 p = crownC + Vector3.Scale(d.normalized * f, radii);
            float tone = 0.82f + R() * 0.28f + 0.1f * d.y;
            var tint = new Color(tone * (0.95f + R() * 0.1f), tone, tone * (0.9f + R() * 0.1f));
            for (int q = 0; q < 3; q++)
                t.Card(p, 1.3f + R() * 0.7f, Quaternion.Euler(R() * 360f, R() * 360f, R() * 360f), crownC, radii, tint);
        }
        return t.Build("Encina_" + seed);
    }

    /// <summary>Pino piñonero: tronco alto y algo torcido, copa plana en forma de sombrilla.</summary>
    static Mesh PineMesh(int seed, out float trunkHeight)
    {
        var rnd = new System.Random(seed);
        float R() => (float)rnd.NextDouble();
        var t = new TreeMesh();

        float h = 5.2f + R() * 1.2f;
        trunkHeight = h;
        Vector3 bend = new Vector3(R() - 0.5f, 0f, R() - 0.5f).normalized * (0.4f + R() * 0.5f);
        var pts = new[] { Vector3.zero, new Vector3(0, 0.4f, 0), bend * 0.25f + Vector3.up * h * 0.35f, bend * 0.7f + Vector3.up * h * 0.7f, bend + Vector3.up * h };
        t.Tube(pts, new[] { 0.32f, 0.25f, 0.22f, 0.18f, 0.14f }, 9);
        Vector3 top = pts[pts.Length - 1];

        Vector3 crownC = top + Vector3.up * 0.8f;
        Vector3 radii = new Vector3(3.3f + R() * 0.8f, 1.0f + R() * 0.25f, 3.3f + R() * 0.8f);

        int branches = 4 + rnd.Next(3);
        for (int b = 0; b < branches; b++)
        {
            float a = (b * 360f / branches + (R() - 0.5f) * 50f) * Mathf.Deg2Rad;
            Vector3 start = Vector3.Lerp(pts[3], top, 0.3f + R() * 0.7f);
            Vector3 end = crownC + new Vector3(Mathf.Cos(a) * radii.x * 0.7f, -0.2f, Mathf.Sin(a) * radii.z * 0.7f);
            t.Tube(new[] { start, Vector3.Lerp(start, end, 0.5f) + Vector3.up * 0.4f, end }, new[] { 0.11f, 0.07f, 0.03f }, 6);
        }

        for (int k = 0; k < 60; k++)
        {
            Vector3 d = RandomOnSphere(rnd);
            d.y = Mathf.Lerp(-0.35f, 1f, Mathf.Abs(d.y));       // casi sin hojas por debajo: copa de sombrilla
            float f = 0.6f + 0.4f * Mathf.Sqrt(R());
            Vector3 p = crownC + Vector3.Scale(d.normalized * f, radii);
            float tone = 0.85f + R() * 0.25f;
            var tint = new Color(tone, tone, tone * 0.95f);
            for (int q = 0; q < 3; q++)
            {
                // Tarjetas más bien tumbadas
                var rot = Quaternion.Euler(90f + (R() - 0.5f) * 70f, R() * 360f, (R() - 0.5f) * 40f);
                t.Card(p, 1.5f + R() * 0.8f, rot, crownC, radii, tint);
            }
        }
        return t.Build("Pino_" + seed);
    }

    static readonly string[] OakPrefabs = { "Arbol_Encina", "Arbol_Encina_B", "Arbol_Encina_C" };
    static readonly string[] PinePrefabs = { "Arbol_Pino", "Arbol_Pino_B" };

    static void ProceduralTrees()
    {
        EnsureFolder(ArtRoot + "/Arboles");
        Material oakBark = BarkMaterial("Corteza_Encina", "bark_brown_02");
        Material pineBark = BarkMaterial("Corteza_Pino", "pine_bark");
        Material oakLeaves = FoliageMaterial("Hojas_Encina", OakLeavesTexture(), new Color(0.95f, 1f, 0.9f));
        Material pineLeaves = FoliageMaterial("Hojas_Pino", PineNeedlesTexture(), Color.white);

        for (int i = 0; i < OakPrefabs.Length; i++)
            TreePrefab(OakPrefabs[i], OakMesh(101 + i * 17, out float th), th, oakBark, oakLeaves);
        for (int i = 0; i < PinePrefabs.Length; i++)
            TreePrefab(PinePrefabs[i], PineMesh(301 + i * 23, out float th), th, pineBark, pineLeaves);
    }

    static Material BarkMaterial(string name, string asset)
    {
        var m = new Material(Shader.Find("Standard")) { name = name, enableInstancing = true };
        Texture2D d = PH(asset, "diff"), nrm = PH(asset, "nor_gl");
        if (d != null) m.SetTexture("_MainTex", d);
        if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
        m.SetColor("_Color", new Color(0.85f, 0.8f, 0.75f));
        m.SetFloat("_Glossiness", 0.1f);
        return SaveMat(m);
    }

    static Material FoliageMaterial(string name, Texture2D tex, Color tint)
    {
        var m = new Material(Shader.Find("GolfClub/Follaje")) { name = name, enableInstancing = true };
        m.SetTexture("_MainTex", tex);
        m.SetColor("_Color", tint);
        return SaveMat(m);
    }

    static void TreePrefab(string name, Mesh mesh, float trunkHeight, Material bark, Material leaves)
    {
        AssetDatabase.CreateAsset(mesh, $"{ArtRoot}/Arboles/{mesh.name}.asset");
        var root = Empty(name, null, Vector3.zero);
        var visual = new GameObject("Arbol");
        visual.transform.SetParent(root.transform, false);
        visual.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = visual.AddComponent<MeshRenderer>();
        mr.sharedMaterials = new[] { bark, leaves };
        var col = root.AddComponent<CapsuleCollider>();
        col.radius = 0.3f;
        col.height = trunkHeight + 0.6f;
        col.center = new Vector3(0f, (trunkHeight + 0.6f) * 0.5f, 0f);
        SavePrefab(root, "Campo");
    }

    // =====================================================================
    //  Cielo, sol y luz ambiente
    // =====================================================================
    static void SkyAndSun(Light sun)
    {
        var skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexture);
        if (skyTex != null)
        {
            var sky = new Material(Shader.Find("Skybox/Panoramic")) { name = "Cielo" };
            sky.SetTexture("_MainTex", skyTex);
            sky.SetFloat("_Mapping", 1f);        // latitud-longitud
            sky.SetFloat("_ImageType", 0f);      // 360°
            sky.SetFloat("_Exposure", 1.05f);
            sky.SetFloat("_Rotation", 0f);
            SaveMat(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 0.8f;
        }

        // El sol sale de donde está en la foto del cielo, así las sombras cuadran
        sun.transform.rotation = Quaternion.LookRotation(-SunDirection);
        sun.intensity = 1.45f;
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.85f;
        sun.shadowBias = 0.04f;
        sun.shadowNormalBias = 0.3f;

        // Niebla con el color del horizonte del cielo
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogDensity = 0.0035f;
        RenderSettings.fogColor = new Color(0.68f, 0.73f, 0.8f);
    }

    /// <summary>
    /// Hornea la luz indirecta del cielo y del sol (lightmaps con oclusión ambiental en edificios y terreno),
    /// las sondas de luz y las sondas de reflejo de cada sala. Ver GolfCourseBuilder.Iluminacion.cs.
    /// </summary>
    static void BakeEnvironmentLighting()
    {
        PrepareBakedLighting();
        var settings = new LightingSettings
        {
            name = "IluminacionCampo",
            bakedGI = true,
            realtimeGI = false,
            autoGenerate = false,
            mixedBakeMode = MixedLightingMode.IndirectOnly,
            lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
            lightmapResolution = 10f,
            lightmapPadding = 3,
            lightmapMaxSize = 1024,
            directionalityMode = LightmapsMode.NonDirectional,
            lightmapCompression = LightmapCompression.NormalQuality,
            ao = true,
            aoMaxDistance = 0.9f,
            aoExponentIndirect = 1.2f,
            aoExponentDirect = 0f,
            directSampleCount = 32,
            indirectSampleCount = 384,
            environmentSampleCount = 384,
            maxBounces = 3,
            filteringMode = LightingSettings.FilterMode.Auto,
            indirectScale = 1.15f,
            albedoBoost = 1f
        };
        string path = "Assets/Scenes/IluminacionCampo.lighting";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(settings, path);
        Lightmapping.lightingSettings = settings;
        bool ok = Lightmapping.Bake();
        Debug.Log($"[GolfCourseBuilder] Iluminación de entorno calculada: {ok}");
    }
}
