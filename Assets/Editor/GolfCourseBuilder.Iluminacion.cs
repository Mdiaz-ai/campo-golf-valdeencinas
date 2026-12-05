using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Iluminación precalculada (GI horneada) para que los interiores no parezcan de plástico:
///  · Los edificios y el terreno son estáticos y reciben luz rebotada + oclusión ambiental en lightmaps.
///  · El sol es "Mixed" (solo la luz indirecta se hornea): las sombras siguen siendo en tiempo real.
///  · Las lámparas siguen en tiempo real porque se encienden y apagan con el interruptor.
///  · Sondas de luz para lo que se mueve (NPC, bolas, objetos cogibles) y una sonda de reflejo por sala.
/// </summary>
public static partial class GolfCourseBuilder
{
    static readonly Dictionary<Mesh, Mesh> lightmapMeshes = new Dictionary<Mesh, Mesh>();

    static void PrepareBakedLighting()
    {
        lightmapMeshes.Clear();
        EnsureFolder(ArtRoot + "/Mallas");

        // ---- 1. Qué se mueve (nunca estático) ----
        var movers = new List<Transform>();
        foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) movers.Add(d.hinge != null ? d.hinge : d.transform);
        foreach (var p in Object.FindObjectsByType<ParasolToggle>(FindObjectsSortMode.None)) if (p.canopy != null) movers.Add(p.canopy);
        foreach (var rb in Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) movers.Add(rb.transform);
        bool Moves(Transform t)
        {
            foreach (var m in movers) if (t == m || t.IsChildOf(m)) return true;
            return false;
        }

        // ---- 2. Edificios estáticos (lo interactivo cuelga de "Interacciones" y queda fuera) ----
        int statics = 0, uvFixed = 0;
        foreach (Renderer r in tEdificios.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer) || Moves(r.transform) || IsTransparent(r)) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (EnsureLightmapUVs(mf)) uvFixed++;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
            ((MeshRenderer)r).receiveGI = ReceiveGI.Lightmaps;
            statics++;
        }

        // Terreno: también horneado (a baja resolución) para que los edificios le hagan sombra suave al suelo
        if (terrain != null)
        {
            GameObjectUtility.SetStaticEditorFlags(terrain.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
            var so = new SerializedObject(terrain);
            var scale = so.FindProperty("m_ScaleInLightmap");
            if (scale != null) { scale.floatValue = 0.2f; so.ApplyModifiedPropertiesWithoutUndo(); }
            else Debug.LogWarning("[GolfCourseBuilder] No encuentro m_ScaleInLightmap en el terreno.");
        }
        Debug.Log($"[GolfCourseBuilder] GI: {statics} objetos estáticos, {uvFixed} con UV2 generadas.");

        // ---- 3. Luces: el sol mixto, el resto en tiempo real (interruptores) ----
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            l.lightmapBakeType = l.type == LightType.Directional ? LightmapBakeType.Mixed : LightmapBakeType.Realtime;
            l.bounceIntensity = 1f;
        }

        // ---- 4. Sondas de luz y de reflejo ----
        LightProbes();
        foreach (var b in new[] { CourseLayout.ClubHouse(), CourseLayout.Cabin() }) RoomReflectionProbes(b);
    }

    static bool IsTransparent(Renderer r)
    {
        foreach (var m in r.sharedMaterials)
            if (m != null && m.renderQueue >= 2900) return true;
        return false;
    }

    /// <summary>Las mallas sin UV2 (primitivas de Unity, mallas torneadas) reciben un desplegado propio para el lightmap.</summary>
    static bool EnsureLightmapUVs(MeshFilter mf)
    {
        Mesh mesh = mf.sharedMesh;
        if (mesh.uv2 != null && mesh.uv2.Length == mesh.vertexCount) return false;
        if (!lightmapMeshes.TryGetValue(mesh, out Mesh lm))
        {
            string path = AssetDatabase.GetAssetPath(mesh);
            if (path.StartsWith("Assets/"))
            {
                Unwrapping.GenerateSecondaryUVSet(mesh);
                EditorUtility.SetDirty(mesh);
                lm = mesh;
            }
            else
            {
                // Primitiva interna de Unity: copia con UV2 guardada en el proyecto
                lm = Object.Instantiate(mesh);
                lm.name = "LM_" + mesh.name;
                Unwrapping.GenerateSecondaryUVSet(lm);
                AssetDatabase.CreateAsset(lm, $"{ArtRoot}/Mallas/{lm.name}.asset");
            }
            lightmapMeshes[mesh] = lm;
        }
        if (mf.sharedMesh != lm) mf.sharedMesh = lm;
        return true;
    }

    static void LightProbes()
    {
        var pts = new List<Vector3>();
        var buildings = new[] { CourseLayout.ClubHouse(), CourseLayout.Cabin() };

        foreach (var b in buildings)
        {
            // Dentro: 4 sondas por celda de 2x2 m a tres alturas
            foreach (float h in new[] { 0.35f, 1.5f, b.wallHeight - 0.35f })
                for (int i = 0; i < b.nx; i++)
                    for (int j = 0; j < b.nz; j++)
                        foreach (float fi in new[] { 0.27f, 0.73f })
                            foreach (float fj in new[] { 0.27f, 0.73f })
                                pts.Add(b.Cell(i + fi, j + fj) + Vector3.up * h);

            // Anillo exterior pegado a las fachadas: la transición dentro/fuera queda en la pared
            Vector3 o = b.origin;
            float W = b.Width, D = b.Depth, m = 0.7f;
            foreach (float h in new[] { 0.35f, 1.6f, b.wallHeight + 0.5f })
            {
                for (float x = -m; x <= W + m + 0.01f; x += 2f)
                {
                    pts.Add(new Vector3(o.x + x, o.y + h, o.z - m));
                    pts.Add(new Vector3(o.x + x, o.y + h, o.z + D + m));
                }
                for (float z = 1f; z < D; z += 2f)
                {
                    pts.Add(new Vector3(o.x - m, o.y + h, o.z + z));
                    pts.Add(new Vector3(o.x + W + m, o.y + h, o.z + z));
                }
            }
        }

        // Campo: rejilla de 6 m siguiendo el terreno
        Vector3 tp = CourseLayout.TerrainPos, ts = CourseLayout.TerrainSize;
        for (float x = tp.x + 3f; x < tp.x + ts.x; x += 6f)
            for (float z = tp.z + 3f; z < tp.z + ts.z; z += 6f)
            {
                bool inside = false;
                foreach (var b in buildings)
                {
                    Vector3 o = b.origin;
                    if (x > o.x - 1.5f && x < o.x + b.Width + 1.5f && z > o.z - 1.5f && z < o.z + b.Depth + 1.5f) inside = true;
                }
                if (inside) continue;
                float y = terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : 0f;
                y = Mathf.Max(y, CourseLayout.WaterLevel);
                pts.Add(new Vector3(x, y + 0.4f, z));
                pts.Add(new Vector3(x, y + 3f, z));
            }

        var go = Empty("Sondas_Luz", tEntorno, Vector3.zero);
        go.AddComponent<LightProbeGroup>().probePositions = pts.ToArray();
        Debug.Log($"[GolfCourseBuilder] {pts.Count} sondas de luz.");
    }

    static void RoomReflectionProbes(CourseLayout.Building b)
    {
        var parent = Empty("Reflejos_" + b.name, tEntorno, Vector3.zero).transform;
        foreach (var room in b.rooms)
        {
            Vector3 a = b.Cell(room.i0, room.j0), c = b.Cell(room.i1 + 1, room.j1 + 1);
            Vector3 size = new Vector3(c.x - a.x, b.wallHeight, c.z - a.z);
            var go = Empty("Reflejo_" + room.name, parent, (a + c) * 0.5f + Vector3.up * (b.wallHeight * 0.5f));
            var p = go.AddComponent<ReflectionProbe>();
            p.mode = ReflectionProbeMode.Baked;
            p.size = size + new Vector3(0.2f, 0.05f, 0.2f);
            p.boxProjection = true;
            p.resolution = 128;
            p.hdr = true;
            p.importance = 2;
            p.blendDistance = 0.6f;
            p.intensity = 1f;
        }
    }
}
