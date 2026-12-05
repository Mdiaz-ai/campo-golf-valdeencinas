using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Documentación generada desde los mismos datos que la escena:
///  - plano_general.svg: plano con escala, zonificación, recorridos y puntos de interacción.
///  - planta_casa_club.svg / planta_cabana.svg: plantas con el módulo de 2 m y el prefab de cada tramo.
///  - lista_prefabs.md: prefabs del kit y cuántas veces se usan en la escena.
///  - capturas PNG (vista cenital sin tejados y vistas en primera persona).
/// </summary>
public static partial class GolfCourseBuilder
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static string F(float v) => v.ToString("0.##", Inv);

    static void ExportDocs()
    {
        string dir = Path.Combine(Directory.GetCurrentDirectory(), DocsRoot);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "plano_general.svg"), GeneralPlan(), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(dir, "planta_casa_club.svg"), FloorPlan(CourseLayout.ClubHouse(), 46f), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(dir, "planta_cabana.svg"), FloorPlan(CourseLayout.Cabin(), 70f), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(dir, "lista_prefabs.md"), PrefabList(), new UTF8Encoding(false));
        try { Captures(dir); }
        catch (System.Exception e) { Debug.LogWarning("[GolfCourseBuilder] No se pudieron hacer capturas: " + e.Message); }
    }

    // =====================================================================
    //  Plano general
    // =====================================================================
    const float S = 9f;                      // píxeles por metro
    const float MapX0 = -48f, MapZ1 = 34f;   // esquina superior izquierda del plano (m)
    static float X(float x) => 30f + (x - MapX0) * S;
    static float Y(float z) => 80f + (MapZ1 - z) * S;

    static string Col(SurfaceType s) => s switch
    {
        SurfaceType.Fairway => "#86c552",
        SurfaceType.Green => "#a4e06a",
        SurfaceType.Fringe => "#78b84a",
        SurfaceType.Bunker => "#efdcaa",
        SurfaceType.Water => "#5a9cc4",
        SurfaceType.Path => "#cfc4ab",
        _ => "#5f8f3c"
    };

    static string GeneralPlan()
    {
        var sb = new StringBuilder();
        float W = 1300f, H = 860f;
        sb.Append($"<svg xmlns='http://www.w3.org/2000/svg' width='{W}' height='{H}' viewBox='0 0 {W} {H}' font-family='Segoe UI, Arial, sans-serif'>\n");
        sb.Append("<defs><marker id='arr' viewBox='0 0 10 10' refX='5' refY='5' markerWidth='5' markerHeight='5' orient='auto-start-reverse'><path d='M0,0 L10,5 L0,10 z' fill='#c0392b'/></marker>" +
                  "<marker id='arrS' viewBox='0 0 10 10' refX='5' refY='5' markerWidth='5' markerHeight='5' orient='auto-start-reverse'><path d='M0,0 L10,5 L0,10 z' fill='#e67e22'/></marker></defs>\n");
        sb.Append($"<rect width='{W}' height='{H}' fill='#ffffff'/>\n");
        sb.Append("<text x='30' y='40' font-size='26' font-weight='700' fill='#1f4d2b'>Club de Golf Valdeencinas · Plano general</text>\n");
        sb.Append("<text x='30' y='64' font-size='14' fill='#444'>Escala 1 unidad de Unity = 1 m · Recinto vallado 88 × 66 m = 5.808 m² · Pitch &amp; putt de 2 hoyos (par 6)</text>\n");

        // Terreno exterior y recinto
        sb.Append($"<rect x='{F(X(MapX0))}' y='{F(Y(MapZ1))}' width='{F(96 * S)}' height='{F(76 * S)}' fill='#a9bf8c'/>\n");
        Rect f = CourseLayout.Fence;
        sb.Append($"<rect x='{F(X(f.xMin))}' y='{F(Y(f.yMax))}' width='{F(f.width * S)}' height='{F(f.height * S)}' fill='{Col(SurfaceType.Rough)}'/>\n");

        // Zonas por prioridad (rough < calle < camino < antegreen < green < bunker < agua)
        foreach (var z in zones.OrderBy(z => (int)z.surface))
        {
            if (z.shape == ZoneShape.Ellipse)
                sb.Append($"<ellipse cx='{F(X(z.a.x))}' cy='{F(Y(z.a.z))}' rx='{F(z.radii.x * S)}' ry='{F(z.radii.y * S)}' transform='rotate({F(z.yaw)} {F(X(z.a.x))} {F(Y(z.a.z))})' fill='{Col(z.surface)}'/>\n");
            else
                sb.Append($"<line x1='{F(X(z.a.x))}' y1='{F(Y(z.a.z))}' x2='{F(X(z.b.x))}' y2='{F(Y(z.b.z))}' stroke='{Col(z.surface)}' stroke-width='{F(z.radius * 2 * S)}' stroke-linecap='round'/>\n");
        }

        // Árboles
        foreach (Vector3 t in trees)
            sb.Append($"<circle cx='{F(X(t.x))}' cy='{F(Y(t.z))}' r='{F(2f * S)}' fill='#2f5a24' fill-opacity='0.55' stroke='#24461b' stroke-width='1'/>\n");

        // Puente y fuente
        Vector3 a = CourseLayout.BridgeA, b = CourseLayout.BridgeB;
        sb.Append($"<line x1='{F(X(a.x))}' y1='{F(Y(a.z))}' x2='{F(X(b.x))}' y2='{F(Y(b.z))}' stroke='#8a6a45' stroke-width='{F(2 * S)}'/>\n");
        sb.Append($"<circle cx='{F(X(CourseLayout.LakeCenter.x))}' cy='{F(Y(CourseLayout.LakeCenter.z))}' r='{F(1.5f * S)}' fill='#ddd' stroke='#777'/>\n");

        // Terrazas y edificios
        foreach (Rect r in new[] { CourseLayout.ClubTerrace, CourseLayout.CabinTerrace })
            sb.Append($"<rect x='{F(X(r.xMin))}' y='{F(Y(r.yMax))}' width='{F(r.width * S)}' height='{F(r.height * S)}' fill='#c9a57a' stroke='#8a6a45'/>\n");
        foreach (var bld in new[] { CourseLayout.ClubHouse(), CourseLayout.Cabin() }) BuildingOutline(sb, bld, X, Y, S, false);

        // Valla con entrada
        sb.Append($"<rect x='{F(X(f.xMin))}' y='{F(Y(f.yMax))}' width='{F(f.width * S)}' height='{F(f.height * S)}' fill='none' stroke='#fff' stroke-width='3' stroke-dasharray='10 4'/>\n");
        sb.Append($"<rect x='{F(X(-4))}' y='{F(Y(f.yMin) - 4)}' width='{F(8 * S)}' height='8' fill='#cfc4ab'/>\n");

        // Salidas y banderas
        foreach (var h in CourseLayout.Holes)
        {
            sb.Append($"<rect x='{F(X(h.tee.x) - 9)}' y='{F(Y(h.tee.z) - 6)}' width='18' height='12' fill='#2d6cdf' stroke='#fff'/>\n");
            sb.Append($"<text x='{F(X(h.tee.x))}' y='{F(Y(h.tee.z) + 4)}' font-size='10' fill='#fff' text-anchor='middle' font-weight='700'>T{h.number}</text>\n");
            sb.Append($"<line x1='{F(X(h.cup.x))}' y1='{F(Y(h.cup.z))}' x2='{F(X(h.cup.x))}' y2='{F(Y(h.cup.z) - 18)}' stroke='#222' stroke-width='2'/>\n");
            sb.Append($"<path d='M{F(X(h.cup.x))},{F(Y(h.cup.z) - 18)} l12,4 l-12,4 z' fill='#d62828'/>\n");
            sb.Append($"<circle cx='{F(X(h.cup.x))}' cy='{F(Y(h.cup.z))}' r='3' fill='#111'/>\n");
            float len = Vector2.Distance(new Vector2(h.tee.x, h.tee.z), new Vector2(h.cup.x, h.cup.z));
            sb.Append($"<line x1='{F(X(h.tee.x))}' y1='{F(Y(h.tee.z))}' x2='{F(X(h.cup.x))}' y2='{F(Y(h.cup.z))}' stroke='#fff' stroke-width='1.2' stroke-dasharray='3 4'/>\n");
            Vector3 mid = (h.tee + h.cup) * 0.5f;
            sb.Append($"<text x='{F(X(mid.x) + 8)}' y='{F(Y(mid.z))}' font-size='12' fill='#fff' font-weight='700'>{len:0} m</text>\n");
        }
        foreach (Vector3 c in CourseLayout.PracticeCups)
            sb.Append($"<circle cx='{F(X(c.x))}' cy='{F(Y(c.z))}' r='3.5' fill='#f1c40f' stroke='#111'/>\n");

        // Recorrido principal y atajo
        Vector2[] route =
        {
            new Vector2(0, -38), new Vector2(0, -27), new Vector2(1, -21), new Vector2(1.5f, -15), new Vector2(-3, -13), new Vector2(-26, -16),
            new Vector2(-33, -12), new Vector2(-23, 6), new Vector2(-21, 17), new Vector2(-12, 19.5f), new Vector2(-3, 22.5f),
            new Vector2(3, 18), new Vector2(5, 4), new Vector2(22, -8), new Vector2(28, -6), new Vector2(24, -10), new Vector2(12, -14), new Vector2(3, -13.5f)
        };
        sb.Append("<polyline points='" + string.Join(" ", route.Select(p => $"{F(X(p.x))},{F(Y(p.y))}")) + "' fill='none' stroke='#c0392b' stroke-width='2.6' stroke-dasharray='9 5' marker-mid='url(#arr)' marker-end='url(#arr)'/>\n");
        sb.Append($"<polyline points='{F(X(3))},{F(Y(22))} {F(X(a.x))},{F(Y(a.z))} {F(X(b.x))},{F(Y(b.z))} {F(X(27))},{F(Y(4))}' fill='none' stroke='#e67e22' stroke-width='2.6' stroke-dasharray='4 4' marker-end='url(#arrS)'/>\n");

        // Puntos de interacción, tomados de la escena
        foreach (var (pos, sym, color) in InteractionMarkers())
        {
            sb.Append($"<circle cx='{F(X(pos.x))}' cy='{F(Y(pos.z))}' r='6.5' fill='{color}' stroke='#fff' stroke-width='1.5'/>\n");
            sb.Append($"<text x='{F(X(pos.x))}' y='{F(Y(pos.z) + 3.5f)}' font-size='9' font-weight='700' fill='#fff' text-anchor='middle'>{sym}</text>\n");
        }

        // Etiquetas de zonas
        foreach (var (text, x, z) in new[] { ("CASA CLUB", 0f, -31.8f), ("HOYO 1 · El Encinar", -37f, -3f), ("HOYO 2 · La Fuente", 30f, 12f), ("LA CABAÑA", -12f, 25.2f),
                                              ("PUTTING GREEN", 26f, -31f), ("ENTRADA", 8.5f, -34.6f), ("Lago y fuente", 16f, 3.3f), ("Encinar", -11f, -4f), ("Terraza", -10.5f, -15.5f) })
            sb.Append($"<text x='{F(X(x))}' y='{F(Y(z))}' font-size='13' font-weight='700' text-anchor='middle' fill='#fff' stroke='#1b3015' stroke-width='3' paint-order='stroke'>{text}</text>\n");

        // Norte y escala
        float nx = 1250f, ny = 46f;
        sb.Append($"<g transform='translate({F(nx)},{F(ny)})'><circle r='20' fill='#fff' fill-opacity='0.85' stroke='#333'/><path d='M0,-16 L7,8 L0,3 L-7,8 z' fill='#c0392b'/><text y='-24' font-size='14' font-weight='700' text-anchor='middle'>N</text></g>\n");
        float sx = X(-44f), sy = Y(-40.2f);
        for (int i = 0; i < 2; i++)
            sb.Append($"<rect x='{F(sx + i * 10 * S)}' y='{F(sy)}' width='{F(10 * S)}' height='7' fill='{(i == 0 ? "#222" : "#fff")}' stroke='#222'/>\n");
        sb.Append($"<text x='{F(sx)}' y='{F(sy - 4)}' font-size='11'>0</text><text x='{F(sx + 10 * S)}' y='{F(sy - 4)}' font-size='11' text-anchor='middle'>10</text><text x='{F(sx + 20 * S)}' y='{F(sy - 4)}' font-size='11' text-anchor='middle'>20 m</text>\n");

        // Leyenda
        float lx = 920f, ly = 100f;
        sb.Append($"<text x='{lx}' y='{ly}' font-size='16' font-weight='700' fill='#1f4d2b'>Zonificación</text>\n");
        ly += 12;
        foreach (var (name, color) in new[] { ("Rough", Col(SurfaceType.Rough)), ("Calle", Col(SurfaceType.Fairway)), ("Antegreen", Col(SurfaceType.Fringe)), ("Green", Col(SurfaceType.Green)),
                                              ("Bunker (arena)", Col(SurfaceType.Bunker)), ("Agua (lago)", Col(SurfaceType.Water)), ("Camino", Col(SurfaceType.Path)), ("Tarima / terraza", "#c9a57a"), ("Árboles (encinas y pinos)", "#2f5a24") })
        {
            sb.Append($"<rect x='{lx}' y='{ly}' width='22' height='14' fill='{color}' stroke='#555'/><text x='{lx + 30}' y='{ly + 12}' font-size='13'>{name}</text>\n");
            ly += 20;
        }
        ly += 12;
        sb.Append($"<text x='{lx}' y='{ly}' font-size='16' font-weight='700' fill='#1f4d2b'>Recorridos</text>\n");
        ly += 18;
        sb.Append($"<line x1='{lx}' y1='{ly}' x2='{lx + 40}' y2='{ly}' stroke='#c0392b' stroke-width='2.6' stroke-dasharray='9 5'/><text x='{lx + 48}' y='{ly + 4}' font-size='13'>Recorrido principal (2–4 min andando)</text>\n");
        ly += 20;
        sb.Append($"<line x1='{lx}' y1='{ly}' x2='{lx + 40}' y2='{ly}' stroke='#e67e22' stroke-width='2.6' stroke-dasharray='4 4'/><text x='{lx + 48}' y='{ly + 4}' font-size='13'>Atajo por el puente (punto de Steiner)</text>\n");
        ly += 20;
        sb.Append($"<line x1='{lx}' y1='{ly}' x2='{lx + 40}' y2='{ly}' stroke='#888' stroke-width='1.2' stroke-dasharray='3 4'/><text x='{lx + 48}' y='{ly + 4}' font-size='13'>Línea de juego salida → bandera</text>\n");
        ly += 28;
        sb.Append($"<text x='{lx}' y='{ly}' font-size='16' font-weight='700' fill='#1f4d2b'>Puntos de interacción</text>\n");
        ly += 10;
        foreach (var (sym, color, text) in MarkerLegend)
        {
            ly += 20;
            sb.Append($"<circle cx='{lx + 8}' cy='{ly - 4}' r='7' fill='{color}' stroke='#fff'/><text x='{lx + 8}' y='{ly - 0.5f}' font-size='9' font-weight='700' fill='#fff' text-anchor='middle'>{sym}</text><text x='{lx + 22}' y='{ly}' font-size='13'>{text}</text>\n");
        }
        ly += 30;
        sb.Append($"<rect x='{lx}' y='{ly - 10}' width='18' height='12' fill='#2d6cdf'/><text x='{lx + 26}' y='{ly}' font-size='13'>Salida (T1, T2) · bandera roja = hoyo</text>\n");
        ly += 20;
        sb.Append($"<circle cx='{lx + 9}' cy='{ly - 4}' r='4' fill='#f1c40f' stroke='#111'/><text x='{lx + 26}' y='{ly}' font-size='13'>Hoyos de prácticas</text>\n");
        sb.Append("</svg>\n");
        return sb.ToString();
    }

    static readonly (string sym, string color, string text)[] MarkerLegend =
    {
        ("N", "#8e44ad", "Conversar: NPC (recepcionista, camareros)"),
        ("T", "#2d6cdf", "Empezar hoyo (salida)"),
        ("C", "#16a085", "Coger: refrescos, bolas, palos, trofeo"),
        ("i", "#2c3e50", "Leer: carteles y fichas"),
        ("A", "#d35400", "Activar: interruptores, gramola, tele, grifos, caja y timbre"),
        ("P", "#7f8c8d", "Abrir: puertas y taquillas"),
    };

    static List<(Vector3 pos, string sym, string color)> InteractionMarkers()
    {
        var list = new List<(Vector3, string, string)>();
        foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!(c is IInteractable)) continue;
            string sym = c switch
            {
                NpcDialogue _ => "N",
                TeeBox _ => "T",
                ItemDispenser _ => "C",
                GolfBall _ => null,
                Grabbable _ => "C",
                InfoPoint _ => "i",
                LightSwitch _ => "A",
                Jukebox _ => "A",
                Television _ => "A",
                WaterTap _ => "A",
                CashRegister _ => "A",
                ServiceBell _ => "A",
                Door d => d.label.StartsWith("puerta") ? null : "P",   // puertas normales: se ven en las plantas
                _ => null
            };
            if (sym == null) continue;
            string color = MarkerLegend.First(m => m.sym == sym).color;
            list.Add((c.transform.position, sym, color));
        }
        return list;
    }

    // =====================================================================
    //  Plantas de edificios con el código de prefab de cada tramo
    // =====================================================================
    static void BuildingOutline(StringBuilder sb, CourseLayout.Building b, System.Func<float, float> fx, System.Func<float, float> fy, float s, bool detailed)
    {
        Vector3 o = b.origin;
        sb.Append($"<rect x='{F(fx(o.x))}' y='{F(fy(o.z + b.Depth))}' width='{F(b.Width * s)}' height='{F(b.Depth * s)}' fill='{(b.wood ? "#e8d2b0" : "#f1ece2")}'/>\n");
        if (detailed)
        {
            for (int i = 1; i < b.nx; i++)
                sb.Append($"<line x1='{F(fx(o.x + 2 * i))}' y1='{F(fy(o.z))}' x2='{F(fx(o.x + 2 * i))}' y2='{F(fy(o.z + b.Depth))}' stroke='#bbb' stroke-dasharray='3 3'/>\n");
            for (int j = 1; j < b.nz; j++)
                sb.Append($"<line x1='{F(fx(o.x))}' y1='{F(fy(o.z + 2 * j))}' x2='{F(fx(o.x + b.Width))}' y2='{F(fy(o.z + 2 * j))}' stroke='#bbb' stroke-dasharray='3 3'/>\n");
        }

        void Seg(Vector2 p0, Vector2 p1, char code, Vector2 inward)
        {
            float x0 = fx(p0.x), y0 = fy(p0.y), x1 = fx(p1.x), y1 = fy(p1.y);
            float wt = Mathf.Max(3f, 0.2f * s);
            switch (code)
            {
                case 'W':
                    sb.Append($"<line x1='{F(x0)}' y1='{F(y0)}' x2='{F(x1)}' y2='{F(y1)}' stroke='#333' stroke-width='{F(wt)}' stroke-linecap='square'/>\n");
                    break;
                case 'V':
                    sb.Append($"<line x1='{F(x0)}' y1='{F(y0)}' x2='{F(x1)}' y2='{F(y1)}' stroke='#333' stroke-width='{F(wt)}'/>\n");
                    sb.Append($"<line x1='{F(Mathf.Lerp(x0, x1, 0.05f))}' y1='{F(Mathf.Lerp(y0, y1, 0.05f))}' x2='{F(Mathf.Lerp(x0, x1, 0.95f))}' y2='{F(Mathf.Lerp(y0, y1, 0.95f))}' stroke='#8fd3ff' stroke-width='{F(wt * 0.55f)}'/>\n");
                    break;
                case 'D':
                case 'L':
                {
                    float jx = Mathf.Lerp(x0, x1, 0.075f), jy = Mathf.Lerp(y0, y1, 0.075f);
                    float ex = Mathf.Lerp(x0, x1, 0.925f), ey = Mathf.Lerp(y0, y1, 0.925f);
                    sb.Append($"<line x1='{F(x0)}' y1='{F(y0)}' x2='{F(jx)}' y2='{F(jy)}' stroke='#333' stroke-width='{F(wt)}'/><line x1='{F(ex)}' y1='{F(ey)}' x2='{F(x1)}' y2='{F(y1)}' stroke='#333' stroke-width='{F(wt)}'/>\n");
                    float r = Vector2.Distance(new Vector2(jx, jy), new Vector2(ex, ey));
                    Vector2 n = new Vector2(inward.x, -inward.y).normalized;
                    float tx = jx + n.x * r, ty = jy + n.y * r;
                    string stroke = code == 'L' ? "#c0392b" : "#8a6a45";
                    sb.Append($"<line x1='{F(jx)}' y1='{F(jy)}' x2='{F(tx)}' y2='{F(ty)}' stroke='{stroke}' stroke-width='2'/>\n");
                    sb.Append($"<path d='M{F(tx)},{F(ty)} A{F(r)},{F(r)} 0 0,{(Cross(new Vector2(ex - jx, ey - jy), new Vector2(tx - jx, ty - jy)) > 0 ? 0 : 1)} {F(ex)},{F(ey)}' fill='none' stroke='{stroke}' stroke-width='1' stroke-dasharray='3 2'/>\n");
                    break;
                }
                case 'O':
                    sb.Append($"<line x1='{F(x0)}' y1='{F(y0)}' x2='{F(x1)}' y2='{F(y1)}' stroke='#333' stroke-width='1' stroke-dasharray='2 3'/>\n");
                    break;
            }
            if (detailed && code != ' ')
            {
                float cx = (x0 + x1) / 2f + inward.x * 14f, cy = (y0 + y1) / 2f - inward.y * 14f;
                sb.Append($"<text x='{F(cx)}' y='{F(cy + 4)}' font-size='11' font-weight='700' text-anchor='middle' fill='#1f4d2b'>{code}</text>\n");
            }
        }

        for (int k = 0; k < b.south.Length; k++) Seg(new Vector2(o.x + 2 * k, o.z), new Vector2(o.x + 2 * k + 2, o.z), b.south[k], Vector2.up);
        for (int k = 0; k < b.north.Length; k++) Seg(new Vector2(o.x + 2 * k, o.z + b.Depth), new Vector2(o.x + 2 * k + 2, o.z + b.Depth), b.north[k], Vector2.down);
        for (int k = 0; k < b.west.Length; k++) Seg(new Vector2(o.x, o.z + 2 * k), new Vector2(o.x, o.z + 2 * k + 2), b.west[k], Vector2.right);
        for (int k = 0; k < b.east.Length; k++) Seg(new Vector2(o.x + b.Width, o.z + 2 * k), new Vector2(o.x + b.Width, o.z + 2 * k + 2), b.east[k], Vector2.left);
        foreach (var iw in b.interior)
            for (int k = 0; k < iw.pattern.Length; k++)
            {
                if (iw.alongX) Seg(new Vector2(o.x + 2 * (iw.from + k), o.z + 2 * iw.line), new Vector2(o.x + 2 * (iw.from + k + 1), o.z + 2 * iw.line), iw.pattern[k], Vector2.up);
                else Seg(new Vector2(o.x + 2 * iw.line, o.z + 2 * (iw.from + k)), new Vector2(o.x + 2 * iw.line, o.z + 2 * (iw.from + k + 1)), iw.pattern[k], Vector2.right);
            }

        foreach (var room in b.rooms)
        {
            float cx = o.x + (room.i0 + room.i1 + 1), cz = o.z + (room.j0 + room.j1 + 1);
            float area = 4f * (room.i1 - room.i0 + 1) * (room.j1 - room.j0 + 1);
            sb.Append($"<text x='{F(fx(cx))}' y='{F(fy(cz))}' font-size='{(detailed ? 15 : 9)}' font-weight='700' text-anchor='middle' fill='#333'>{room.name}</text>\n");
            if (detailed) sb.Append($"<text x='{F(fx(cx))}' y='{F(fy(cz) + 18)}' font-size='12' text-anchor='middle' fill='#666'>{area:0} m² · suelo {(room.floor == "wood" ? "Suelo_Madera_2x2" : "Suelo_Baldosa_2x2")}</text>\n");
        }
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    static string FloorPlan(CourseLayout.Building b, float s)
    {
        float margin = 70f;
        float W = b.Width * s + margin * 2 + 330f, H = b.Depth * s + margin * 2 + 60f;
        Vector3 o = b.origin;
        float fx(float x) => margin + (x - o.x) * s;
        float fy(float z) => margin + 40f + (o.z + b.Depth - z) * s;

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns='http://www.w3.org/2000/svg' width='{F(W)}' height='{F(H)}' viewBox='0 0 {F(W)} {F(H)}' font-family='Segoe UI, Arial, sans-serif'>\n");
        sb.Append($"<rect width='{F(W)}' height='{F(H)}' fill='#fff'/>\n");
        sb.Append($"<text x='{margin}' y='34' font-size='22' font-weight='700' fill='#1f4d2b'>{b.name} · planta ({F(b.Width)} × {F(b.Depth)} m = {F(b.Width * b.Depth)} m²) · módulo 2 × 2 m</text>\n");
        BuildingOutline(sb, b, fx, fy, s, true);

        // Interactivos dentro del edificio
        var rect = new Rect(o.x, o.z, b.Width, b.Depth);
        foreach (var (pos, sym, color) in InteractionMarkers())
        {
            if (!rect.Contains(new Vector2(pos.x, pos.z))) continue;
            sb.Append($"<circle cx='{F(fx(pos.x))}' cy='{F(fy(pos.z))}' r='9' fill='{color}' stroke='#fff' stroke-width='1.5'/><text x='{F(fx(pos.x))}' y='{F(fy(pos.z) + 4)}' font-size='11' font-weight='700' fill='#fff' text-anchor='middle'>{sym}</text>\n");
        }

        // Norte y escala
        float nx = W - 300f, ny = margin + 40f;
        sb.Append($"<g transform='translate({F(nx)},{F(ny)})'><circle r='18' fill='#fff' stroke='#333'/><path d='M0,-14 L6,7 L0,3 L-6,7 z' fill='#c0392b'/><text y='-22' font-size='13' font-weight='700' text-anchor='middle'>N</text></g>\n");
        sb.Append($"<rect x='{F(nx - 18)}' y='{F(ny + 40)}' width='{F(2 * s)}' height='6' fill='#222'/><text x='{F(nx - 18)}' y='{F(ny + 62)}' font-size='11'>2 m (1 módulo)</text>\n");

        // Leyenda de códigos
        string sfx = b.wood ? "_Madera" : "";
        float lx = W - 320f, ly = ny + 100f;
        sb.Append($"<text x='{F(lx)}' y='{F(ly)}' font-size='15' font-weight='700' fill='#1f4d2b'>Prefabs de cada tramo de 2 m</text>\n");
        foreach (var (code, prefab) in new[] { ("W", $"Pared{sfx}_2m"), ("V", $"Pared{sfx}_Ventana_2m"), ("D", $"Pared{sfx}_Puerta_2m (Door)"), ("O", $"Pared{sfx}_Hueco_2m"),
                                               ("—", $"Pilar{sfx}_Esquina en las 4 esquinas"), ("—", $"{(b.wood ? "Techo_Madera_2x2" : "Techo_2x2")} en cada celda") })
        {
            ly += 22;
            sb.Append($"<text x='{F(lx)}' y='{F(ly)}' font-size='13'><tspan font-weight='700'>{code}</tspan>  {prefab}</text>\n");
        }
        ly += 30;
        foreach (var (sym, color, text) in MarkerLegend)
        {
            sb.Append($"<circle cx='{F(lx + 8)}' cy='{F(ly - 4)}' r='8' fill='{color}'/><text x='{F(lx + 8)}' y='{F(ly)}' font-size='10' font-weight='700' fill='#fff' text-anchor='middle'>{sym}</text><text x='{F(lx + 22)}' y='{F(ly)}' font-size='12'>{text}</text>\n");
            ly += 20;
        }
        sb.Append("</svg>\n");
        return sb.ToString();
    }

    // =====================================================================
    //  Lista de prefabs
    // =====================================================================
    static string PrefabList()
    {
        var counts = new Dictionary<string, int>();
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
            GameObject src = PrefabUtility.GetCorrespondingObjectFromSource(go);
            if (src == null) continue;
            counts[src.name] = counts.TryGetValue(src.name, out int n) ? n + 1 : 1;
        }

        var sb = new StringBuilder();
        sb.AppendLine("| Carpeta | Prefab | Usos en la escena |");
        sb.AppendLine("|---|---|---|");
        foreach (string folder in new[] { "Arquitectura", "Mobiliario", "Campo", "Juego" })
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { $"{PrefabRoot}/{folder}" }).OrderBy(g => AssetDatabase.GUIDToAssetPath(g)))
            {
                string name = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                counts.TryGetValue(name, out int n);
                sb.AppendLine($"| {folder} | {name} | {(n > 0 ? n.ToString() : "en tiempo de ejecución")} |");
            }
        return sb.ToString();
    }

    // =====================================================================
    //  Capturas
    // =====================================================================
    static void Captures(string dir)
    {
        Camera map = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c.name == "CamaraMinimapa");
        Render(map, Path.Combine(dir, "vista_cenital.png"), 2048, 1536);

        var shots = new (string file, Vector3 pos, Vector3 look)[]
        {
            ("captura_llegada.png", new Vector3(0f, 1.7f, -39f), new Vector3(0f, 1.5f, -26f)),
            ("captura_terraza.png", new Vector3(-1f, 2.2f, -15.5f), new Vector3(16f, 0f, 12f)),
            ("captura_bar.png", new Vector3(0.5f, 2.1f, -19f), new Vector3(6f, 1.3f, -23f)),
            ("captura_hoyo2.png", new Vector3(-2.5f, 1.7f, 26f), new Vector3(33f, 0f, -3f)),
            ("captura_hoyo1.png", new Vector3(-35f, 1.8f, -18f), new Vector3(-30f, 0f, 20f)),
            ("captura_cabana.png", new Vector3(-6f, 1.8f, 9f), new Vector3(-12f, 1.5f, 19f)),
        };
        var go = new GameObject("CamaraCaptura");
        Camera cam = go.AddComponent<Camera>();
        cam.fieldOfView = 62f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 400f;
        cam.cullingMask = ~(1 << Layers.MapOnly);
        cam.allowHDR = true;
        go.AddComponent<Etalonado>().shader = Shader.Find("Hidden/GolfClub/Etalonado");
        foreach (var s in shots)
        {
            go.transform.SetPositionAndRotation(s.pos, Quaternion.LookRotation(s.look - s.pos));
            Render(cam, Path.Combine(dir, s.file), 1600, 900);
        }
        Object.DestroyImmediate(go);
    }

    static void Render(Camera cam, string path, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        RenderTexture prevTarget = cam.targetTexture, prevActive = RenderTexture.active;
        float prevAspect = cam.aspect;
        cam.targetTexture = rt;
        cam.aspect = w / (float)h;
        bool fog = RenderSettings.fog;
        RenderSettings.fog = !cam.orthographic && fog;
        cam.Render();
        RenderSettings.fog = fog;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = prevTarget;
        cam.aspect = prevAspect;
        RenderTexture.active = prevActive;
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
    }
}
