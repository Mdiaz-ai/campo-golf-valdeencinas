using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Terreno: se esculpe (alturas) y se pinta (capas) con las mismas zonas que usa la bola en el juego,
/// así lo que ves (calle, green, bunker, agua) coincide con cómo rueda la bola.
/// </summary>
public static partial class GolfCourseBuilder
{
    static Terrain terrain;
    static List<CourseLayout.Zone> zones;

    // Capas de pintura
    const int LRough = 0, LFairA = 1, LFairB = 2, LGreen = 3, LFringe = 4, LSand = 5, LPath = 6, LMud = 7;

    static Terrain BuildTerrain(Transform parent)
    {
        zones = CourseLayout.Zones();
        var data = new TerrainData { name = "TerrenoCampo" };
        data.heightmapResolution = 513;
        data.alphamapResolution = 512;
        data.baseMapResolution = 512;
        data.size = CourseLayout.TerrainSize;
        AssetDatabase.CreateAsset(data, $"{ArtRoot}/Terreno/TerrenoCampo.asset");

        // ---------- Alturas ----------
        int res = data.heightmapResolution;
        var heights = new float[res, res];
        Vector3 pos = CourseLayout.TerrainPos, size = CourseLayout.TerrainSize;
        for (int j = 0; j < res; j++)
            for (int i = 0; i < res; i++)
            {
                float x = pos.x + i / (float)(res - 1) * size.x;
                float z = pos.z + j / (float)(res - 1) * size.z;
                heights[j, i] = Mathf.Clamp01((Height(x, z) - pos.y) / size.y);
            }
        data.SetHeights(0, 0, heights);

        // ---------- Capas ----------
        data.terrainLayers = RealisticTerrainLayers() ?? new[]
        {
            Layer("Rough", new Color(0.24f, 0.42f, 0.16f), 0.18f, 3f),
            Layer("CalleA", new Color(0.36f, 0.6f, 0.22f), 0.08f, 4f),
            Layer("CalleB", new Color(0.32f, 0.55f, 0.2f), 0.08f, 4f),
            Layer("Green", new Color(0.33f, 0.66f, 0.26f), 0.04f, 2f),
            Layer("Antegreen", new Color(0.3f, 0.58f, 0.22f), 0.06f, 2f),
            Layer("Arena", new Color(0.88f, 0.8f, 0.6f), 0.1f, 2f),
            Layer("Camino", new Color(0.7f, 0.66f, 0.58f), 0.14f, 2f),
            Layer("Barro", new Color(0.4f, 0.33f, 0.24f), 0.15f, 3f),
        };

        int ares = data.alphamapResolution, layers = data.terrainLayers.Length;
        var alpha = new float[ares, ares, layers];
        for (int j = 0; j < ares; j++)
            for (int i = 0; i < ares; i++)
            {
                // Supermuestreo 2x2 para suavizar los bordes de las zonas
                for (int sj = 0; sj < 2; sj++)
                    for (int si = 0; si < 2; si++)
                    {
                        float x = pos.x + (i + 0.25f + 0.5f * si) / ares * size.x;
                        float z = pos.z + (j + 0.25f + 0.5f * sj) / ares * size.z;
                        alpha[j, i, PaintLayer(x, z)] += 0.25f;
                    }
            }
        data.SetAlphamaps(0, 0, alpha);

        // ---------- Hierba en el rough ----------
        data.SetDetailResolution(256, 16);
        PlantGrass(data);

        GameObject go = Terrain.CreateTerrainGameObject(data);
        go.name = "Terreno";
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        terrain = go.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 3f;
        terrain.basemapDistance = 250f;
        terrain.detailObjectDistance = 32f;
        terrain.detailObjectDensity = 1f;
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
        return terrain;
    }

    static TerrainLayer Layer(string name, Color baseColor, float variation, float tile)
    {
        int seed = name.GetHashCode() & 0xff;
        Texture2D tex = SaveTexture("Terreno_" + name, 128, (x, y) =>
        {
            // Ruido tileable: suma de senos y Perlin periódico
            float u = x / 128f, v = y / 128f;
            float n = 0.5f * Mathf.PerlinNoise(Mathf.Repeat(u, 1f) * 8f + seed, v * 8f + seed)
                    + 0.3f * (Mathf.Sin(u * Mathf.PI * 2f * 5f + seed) * Mathf.Sin(v * Mathf.PI * 2f * 7f) * 0.5f + 0.5f)
                    + 0.2f * ((x * 7919 + y * 104729 + seed * 31) % 97) / 97f;
            float k = 1f + (n - 0.5f) * 2f * variation;
            return new Color(baseColor.r * k, baseColor.g * k, baseColor.b * k, 1f);
        }, true);
        var layer = new TerrainLayer { name = name, diffuseTexture = tex, tileSize = new Vector2(tile, tile), smoothness = 0f, metallic = 0f };
        AssetDatabase.CreateAsset(layer, $"{ArtRoot}/Terreno/{name}.terrainlayer");
        return layer;
    }

    // =====================================================================
    //  Altura del terreno (metros, Y mundial)
    // =====================================================================
    static float BaseHeight(float x, float z) =>
        0.9f * (Mathf.PerlinNoise(x * 0.035f + 31.7f, z * 0.035f + 12.3f) - 0.5f) + 0.012f * z;

    static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

    /// <summary>Distancia (m) desde un punto a un rectángulo (0 dentro).</summary>
    static float RectDistance(Rect r, float x, float z)
    {
        float dx = Mathf.Max(r.xMin - x, 0f, x - r.xMax);
        float dz = Mathf.Max(r.yMin - z, 0f, z - r.yMax);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    static float Height(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        float h = BaseHeight(x, z);

        // Plataformas de los greens (ligeramente elevadas) y de las salidas
        foreach (var hole in CourseLayout.Holes)
        {
            float gTarget = BaseHeight(hole.green.x, hole.green.z) + 0.25f;
            float n = SurfaceZone.EllipseNorm(hole.green, hole.greenYaw, hole.greenRadii.x + 1.6f, hole.greenRadii.y + 1.6f, p);
            // Ligera caída del green hacia la salida para que el putt tenga algo de lectura
            Vector3 toTee = CourseLayout.Dir(hole.green, hole.tee);
            float tilt = -0.025f * Vector3.Dot(p - hole.green, toTee);
            h = Mathf.Lerp(h, gTarget + tilt, 1f - Smooth(1f, 1.7f, n));

            float tTarget = BaseHeight(hole.tee.x, hole.tee.z) + 0.3f;
            float tn = SurfaceZone.EllipseNorm(hole.tee, 0f, 3.2f, 2.8f, p);
            h = Mathf.Lerp(h, tTarget, 1f - Smooth(1f, 1.8f, tn));
        }

        // Explanadas de los edificios
        h = Mathf.Lerp(h, 0f, 1f - Smooth(0f, 4f, RectDistance(new Rect(-15f, -44f, 30f, 32f), x, z)));
        h = Mathf.Lerp(h, 0.3f, 1f - Smooth(0f, 3f, RectDistance(new Rect(-18f, 13f, 12f, 12f), x, z)));
        float pn = SurfaceZone.EllipseNorm(CourseLayout.PuttingCenter, 0f, CourseLayout.PuttingRadii.x + 1.2f, CourseLayout.PuttingRadii.y + 1.2f, p);
        float undulation = 0.08f * Mathf.Sin(x * 0.5f) * Mathf.Cos(z * 0.6f);
        h = Mathf.Lerp(h, 0.05f + undulation, 1f - Smooth(1f, 1.8f, pn));

        // Bunkers hundidos
        foreach (var zn in zones)
        {
            if (zn.surface != SurfaceType.Bunker) continue;
            float n = zn.Norm(p);
            h -= 0.45f * (1f - Smooth(0.55f, 1.15f, n));
        }

        // Lago
        float ln = SurfaceZone.EllipseNorm(CourseLayout.LakeCenter, CourseLayout.LakeYaw, CourseLayout.LakeRadii.x, CourseLayout.LakeRadii.y, p);
        if (ln < 1.45f)
        {
            float bottom = -1.5f, shore = CourseLayout.WaterLevel - 0.12f;
            float inside = Mathf.Lerp(bottom, shore, Smooth(0.3f, 1f, ln));
            float outside = Mathf.Lerp(shore, h, Smooth(1f, 1.45f, ln));
            h = ln < 1f ? inside : Mathf.Min(h, outside);
        }

        // Rellanos en los extremos del puente
        foreach (Vector3 e in new[] { CourseLayout.BridgeA, CourseLayout.BridgeB })
        {
            float d = Vector2.Distance(new Vector2(x, z), new Vector2(e.x, e.z));
            h = Mathf.Lerp(h, 0.12f, 1f - Smooth(1.5f, 3f, d));
        }

        // Talud perimetral fuera de la valla (borde del espacio)
        float outDist = Mathf.Max(CourseLayout.Fence.xMin - x, x - CourseLayout.Fence.xMax, z - CourseLayout.Fence.yMax);
        if (outDist > 0f) h += Mathf.Min(outDist, 6f) * 0.35f;

        return h;
    }

    // =====================================================================
    //  Pintura
    // =====================================================================
    static int PaintLayer(float x, float z)
    {
        var p = new Vector3(x, 0, z);
        SurfaceType best = SurfaceType.Rough;
        foreach (var zn in zones)
            if (zn.surface > best && zn.Contains(p)) best = zn.surface;

        switch (best)
        {
            case SurfaceType.Fairway:
                // Rayas de corte alternas, como un campo recién segado
                return Mathf.FloorToInt((x * 0.8f + z * 0.6f) / 3f) % 2 == 0 ? LFairA : LFairB;
            case SurfaceType.Green: return LGreen;
            case SurfaceType.Fringe: return LFringe;
            case SurfaceType.Bunker: return LSand;
            case SurfaceType.Path: return LPath;
            case SurfaceType.Water: return LMud;
        }
        // Orilla del lago y explanadas de los edificios
        float ln = SurfaceZone.EllipseNorm(CourseLayout.LakeCenter, CourseLayout.LakeYaw, CourseLayout.LakeRadii.x, CourseLayout.LakeRadii.y, p);
        if (ln < 1.12f) return LMud;
        return LRough;
    }
}
