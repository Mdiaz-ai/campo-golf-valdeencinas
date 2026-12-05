using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Construye el proyecto completo desde el plano (CourseLayout):
///   materiales → kit de prefabs → terreno esculpido y pintado → escena → plano SVG y capturas.
/// Menú: Golf / Construir todo.  También se puede lanzar en modo batch (-executeMethod GolfCourseBuilder.BuildAllBatch).
/// </summary>
public static partial class GolfCourseBuilder
{
    public const string ScenePath = "Assets/Scenes/CampoDeGolf.unity";
    const string PrefabRoot = "Assets/Prefabs";
    const string ArtRoot = "Assets/Art";
    const string DocsRoot = "Assets/Docs";

    static Font font;
    static readonly Dictionary<string, Material> M = new Dictionary<string, Material>();
    static readonly Dictionary<string, GameObject> P = new Dictionary<string, GameObject>();

    [MenuItem("Golf/Construir todo")]
    public static void BuildAll()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        M.Clear();
        P.Clear();

        SetupProject();
        CleanGenerated();
        ConfigureThirdPartyTextures();
        CreateMaterials();
        CreatePrefabs();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        BuildScene();
        EditorSceneManager.SaveScene(scene, ScenePath);
        BakeEnvironmentLighting();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        ExportDocs();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[GolfCourseBuilder] Construcción terminada.");
    }

    public static void BuildAllBatch()
    {
        try
        {
            BuildAll();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // =====================================================================
    //  Proyecto
    // =====================================================================
    static void SetupProject()
    {
        // Capas
        SetLayer(Layers.PlayerBlocker, "PlayerBlocker");
        SetLayer(Layers.Ball, "GolfBall");
        SetLayer(Layers.Roof, "Roof");
        SetLayer(Layers.MapOnly, "MapOnly");
        SetLayer(Layers.Player, "Player");
        Physics.IgnoreLayerCollision(Layers.PlayerBlocker, Layers.Ball, true);
        Physics.IgnoreLayerCollision(Layers.Player, Layers.Ball, true);

        // Player
        PlayerSettings.companyName = "UPM Sistemas Interactivos";
        PlayerSettings.productName = "Campo de Golf Valdeencinas";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.runInBackground = true;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;   // necesario en GitHub Pages
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.defaultWebScreenWidth = 1280;
        PlayerSettings.defaultWebScreenHeight = 720;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);

        // Calidad: sombras hasta 70 m en todos los niveles
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.shadowDistance = 70f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.softParticles = false;
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 4);
        }
        QualitySettings.SetQualityLevel(current, false);
    }

    static void SetLayer(int index, string name)
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        layers.GetArrayElementAtIndex(index).stringValue = name;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CleanGenerated()
    {
        foreach (string path in new[] { PrefabRoot, ArtRoot, ScenePath, "Assets/Scenes/CampoDeGolf" })
            if (AssetDatabase.IsValidFolder(path) || File.Exists(path)) AssetDatabase.DeleteAsset(path);
        EnsureFolder(PrefabRoot + "/Arquitectura");
        EnsureFolder(PrefabRoot + "/Mobiliario");
        EnsureFolder(PrefabRoot + "/Campo");
        EnsureFolder(PrefabRoot + "/Juego");
        EnsureFolder(ArtRoot + "/Materiales");
        EnsureFolder(ArtRoot + "/Texturas");
        EnsureFolder(ArtRoot + "/Terreno");
        EnsureFolder("Assets/Scenes");
        EnsureFolder(DocsRoot);
    }

    static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    // =====================================================================
    //  Materiales
    // =====================================================================
    static void CreateMaterials()
    {
        // Texturas fotográficas (Poly Haven, CC0) con proyección triplanar: tile = metros por repetición
        TexMat("Yeso", "painted_plaster_wall", 2.5f, new Color(1f, 0.98f, 0.94f), 0.12f, 0.8f);
        TexMat("Piedra", "painted_plaster_wall", 1.5f, new Color(0.8f, 0.77f, 0.72f), 0.15f, 1.4f);
        TexMat("PiedraClara", "painted_plaster_wall", 2f, new Color(0.9f, 0.87f, 0.82f), 0.15f, 1.2f);
        TexMat("Baldosa", "floor_tiles_06", 1.2f, Color.white, 0.5f);
        TexMat("MaderaSuelo", "wood_floor", 2f, Color.white, 0.4f);
        TexMat("MaderaPared", "raw_plank_wall", 2f, new Color(0.9f, 0.85f, 0.8f), 0.15f);
        TexMat("MaderaOscura", "wood_floor", 1.5f, new Color(0.55f, 0.45f, 0.4f), 0.35f);
        TexMat("Tarima", "wood_floor_deck", 2f, Color.white, 0.25f);
        TexMat("Teja", "clay_roof_tiles_02", 2f, Color.white, 0.15f);
        TexMat("TejaCabana", "roof_slates_02", 2f, Color.white, 0.12f);
        Mat("Metal", new Color(0.65f, 0.66f, 0.68f), 0.6f, 0.8f);
        Mat("Negro", new Color(0.07f, 0.07f, 0.07f), 0.3f);
        Mat("Blanco", new Color(0.95f, 0.95f, 0.94f), 0.3f);
        Mat("BlancoBrillo", new Color(0.97f, 0.97f, 0.97f), 0.75f);
        Mat("Rojo", new Color(0.85f, 0.12f, 0.12f), 0.3f);
        Mat("Amarillo", new Color(0.97f, 0.8f, 0.1f), 0.3f);
        Mat("Azul", new Color(0.15f, 0.35f, 0.8f), 0.3f);
        Mat("VerdeClub", new Color(0.1f, 0.38f, 0.2f), 0.3f);
        Mat("Crema", new Color(0.95f, 0.9f, 0.75f), 0.2f);
        TexMat("Tronco", "bark_brown_02", 1.2f, new Color(0.85f, 0.8f, 0.75f), 0.08f);
        Mat("CopaEncina", new Color(0.2f, 0.35f, 0.15f), 0.05f);
        Mat("CopaEncina2", new Color(0.26f, 0.4f, 0.17f), 0.05f);
        Mat("CopaPino", new Color(0.12f, 0.29f, 0.15f), 0.05f);
        TexMat("Seto", HedgeTexture(), null, 1.2f, new Color(0.74f, 0.8f, 0.66f), 0.05f);
        Mat("Taquilla", new Color(0.3f, 0.45f, 0.55f), 0.5f, 0.3f);
        Mat("Piel", new Color(0.88f, 0.7f, 0.58f), 0.3f);
        Mat("Pelo", new Color(0.24f, 0.16f, 0.1f), 0.2f);
        Mat("CamisaAzul", new Color(0.16f, 0.3f, 0.58f), 0.2f);
        Mat("CamisaBlanca", new Color(0.92f, 0.92f, 0.9f), 0.2f);
        Mat("CamisaRoja", new Color(0.72f, 0.22f, 0.18f), 0.2f);
        Mat("Pantalon", new Color(0.15f, 0.15f, 0.2f), 0.2f);
        Mat("Lata", new Color(0.8f, 0.1f, 0.1f), 0.7f, 0.6f);
        Mat("LataLimon", new Color(0.85f, 0.85f, 0.15f), 0.7f, 0.6f);
        Mat("Oro", new Color(0.95f, 0.75f, 0.25f), 0.8f, 0.9f);
        Mat("Toalla", new Color(0.3f, 0.6f, 0.8f), 0.05f);
        Mat("Pantalla", new Color(0.1f, 0.2f, 0.3f), 0.9f);
        Mat("Coche", new Color(0.9f, 0.9f, 0.88f), 0.6f, 0.1f);
        Mat("TelaVerde", new Color(0.16f, 0.42f, 0.22f), 0.1f);
        Mat("TelaCrema", new Color(0.93f, 0.87f, 0.7f), 0.1f);
        Mat("Fieltro", new Color(0.1f, 0.3f, 0.15f), 0.05f);
        Mat("Gramola", new Color(0.6f, 0.15f, 0.1f), 0.8f, 0.2f);
        Mat("Terracota", new Color(0.62f, 0.32f, 0.2f), 0.15f);

        Transparent("Vidrio", new Color(0.65f, 0.82f, 0.92f, 0.28f), 0.95f);
        WaterMaterial();   // shader propio con ondas y Fresnel (GolfCourseBuilder.Exterior.cs)
        Mat("PlasticoAzul", new Color(0.1f, 0.22f, 0.55f), 0.62f);
        Emissive("LamparaOn", new Color(1f, 0.92f, 0.75f), new Color(1f, 0.85f, 0.6f) * 2.2f);
        Mat("LamparaOff", new Color(0.55f, 0.53f, 0.48f), 0.4f);
        Emissive("Marcador", new Color(1f, 0.85f, 0.1f), new Color(1f, 0.8f, 0.1f) * 1.8f);
        Emissive("Neon", new Color(1f, 0.5f, 0.2f), new Color(1f, 0.45f, 0.15f) * 2f);
        CreateCharacterMaterials();   // ropa, piel, vajilla y bar (GolfCourseBuilder.Personajes.cs)

        // Partículas y estela: Sprites/Default con un círculo suave generado por código.
        Texture2D soft = SaveTexture("Circulo", 64, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y) / 32f;
            float a = Mathf.Clamp01(1f - d);
            return new Color(1f, 1f, 1f, a * a);
        });
        var particle = new Material(Shader.Find("Sprites/Default")) { name = "Particula", mainTexture = soft };
        SaveMat(particle);
        var trail = new Material(Shader.Find("Sprites/Default")) { name = "Estela" };
        SaveMat(trail);
    }

    static Material Mat(string name, Color c, float smooth = 0.2f, float metal = 0f)
    {
        var m = new Material(Shader.Find("Standard")) { name = name, enableInstancing = true };
        m.SetColor("_Color", c);
        m.SetFloat("_Glossiness", smooth);
        m.SetFloat("_Metallic", metal);
        return SaveMat(m);
    }

    static Material Transparent(string name, Color c, float smooth)
    {
        Material m = Mat(name, c, smooth);
        m.SetFloat("_Mode", 3f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.One);
        m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHABLEND_ON");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Emissive(string name, Color c, Color emission)
    {
        Material m = Mat(name, c, 0.5f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emission);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material SaveMat(Material m)
    {
        AssetDatabase.CreateAsset(m, $"{ArtRoot}/Materiales/{m.name}.mat");
        M[m.name] = m;
        return m;
    }

    static Texture2D SaveTexture(string name, int size, Func<float, float, Color> pixel, bool repeat = false)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        float h = size * 0.5f - 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, pixel(repeat ? x : x - h, repeat ? y : y - h));
        tex.Apply();
        string path = $"{ArtRoot}/Texturas/{name}.png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.alphaIsTransparency = !repeat;
        importer.sRGBTexture = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // =====================================================================
    //  Utilidades de construcción
    // =====================================================================
    static GameObject Empty(string name, Transform parent, Vector3 localPos, float yaw = 0f)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        return go;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, string mat,
        bool collider = true, Vector3? euler = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = M[mat];
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, string mat, bool collider = true, Vector3? euler = null)
        => Prim(PrimitiveType.Cube, name, parent, pos, size, mat, collider, euler);

    static void SetLayerRecursive(GameObject go, int layer)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    static void StaticRecursive(GameObject go)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
    }

    /// <summary>Texto en el mundo (canvas world-space): se oculta tras las paredes, a diferencia de TextMesh.</summary>
    static Text WorldText(Transform parent, string text, Vector3 localPos, Vector3 euler, Vector2 sizeMeters, int fontSize, Color color,
        FontStyle style = FontStyle.Bold, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Canvas));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = sizeMeters * 100f;
        rt.localScale = Vector3.one * 0.01f;

        var tgo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        tgo.transform.SetParent(go.transform, false);
        var trt = (RectTransform)tgo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        Text t = tgo.GetComponent<Text>();
        t.font = font;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.alignment = anchor;
        t.color = color;
        t.text = text;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static GameObject SavePrefab(GameObject go, string folder)
    {
        string path = $"{PrefabRoot}/{folder}/{go.name}.prefab";
        GameObject asset = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        P[asset.name] = asset;
        return asset;
    }

    /// <summary>Coloca una instancia de prefab (conectada al prefab, como si se arrastrara a la escena).</summary>
    static GameObject Place(string prefab, Transform parent, Vector3 worldPos, float yaw = 0f, string name = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(P[prefab], parent);
        go.transform.SetPositionAndRotation(worldPos, Quaternion.Euler(0f, yaw, 0f));
        if (name != null) go.name = name;
        return go;
    }

    /// <summary>Registra los cambios hechos por código en una instancia de prefab (si no, se pierden al guardar).</summary>
    static void Record(GameObject instance)
    {
        foreach (Component c in instance.GetComponentsInChildren<Component>(true))
            if (c != null) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
        foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
    }

    static float Ground(Vector3 p)
    {
        Terrain t = Terrain.activeTerrain;
        return t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
    }

    static Vector3 OnGround(float x, float z) => new Vector3(x, Ground(new Vector3(x, 0, z)), z);
}
