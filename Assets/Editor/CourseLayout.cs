using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plano del campo en datos (1 unidad = 1 metro; X = este, Z = norte).
/// Es la única fuente de verdad: con estos datos se esculpe y pinta el terreno, se colocan los
/// prefabs y se dibuja el plano SVG/PDF. Si se cambia algo aquí, cambia todo a la vez.
/// </summary>
public static class CourseLayout
{
    // ----- Límites -----
    public static readonly Rect Fence = new Rect(-44f, -36f, 88f, 66f);        // 88 x 66 = 5.808 m²
    public static readonly Vector3 TerrainPos = new Vector3(-50f, -3f, -42f);
    public static readonly Vector3 TerrainSize = new Vector3(100f, 12f, 80f);
    public const float WaterLevel = -0.35f;
    public const float GateHalfWidth = 2.5f;

    // ----- Zonas de superficie (las mismas formas que usa la bola en el juego) -----
    public struct Zone
    {
        public string name;
        public SurfaceType surface;
        public ZoneShape shape;
        public Vector3 a;       // centro (elipse) o inicio (cápsula)
        public Vector3 b;       // fin (cápsula)
        public Vector2 radii;   // elipse
        public float yaw;       // elipse
        public float radius;    // cápsula

        public static Zone Ellipse(string n, SurfaceType s, float x, float z, float rx, float rz, float yaw = 0f) =>
            new Zone { name = n, surface = s, shape = ZoneShape.Ellipse, a = new Vector3(x, 0, z), radii = new Vector2(rx, rz), yaw = yaw };

        public static Zone Capsule(string n, SurfaceType s, float x0, float z0, float x1, float z1, float r) =>
            new Zone { name = n, surface = s, shape = ZoneShape.Capsule, a = new Vector3(x0, 0, z0), b = new Vector3(x1, 0, z1), radius = r };

        public float Norm(Vector3 p) => shape == ZoneShape.Ellipse
            ? SurfaceZone.EllipseNorm(a, yaw, radii.x, radii.y, p)
            : SurfaceZone.CapsuleDistance(a, b, p) / radius;

        public bool Contains(Vector3 p) => Norm(p) <= 1f;
    }

    // ----- Hoyos -----
    public struct HoleData
    {
        public int number, par;
        public string name;
        public Vector3 tee, green, cup;
        public Vector2 greenRadii;
        public float greenYaw;
        public string tip;
    }

    public static readonly HoleData[] Holes =
    {
        new HoleData
        {
            number = 1, par = 3, name = "El Encinar",
            tee = new Vector3(-34f, 0, -14f), green = new Vector3(-30f, 0, 20f), cup = new Vector3(-29f, 0, 21f),
            greenRadii = new Vector2(7.5f, 6f), greenYaw = 10f,
            tip = "Hoyo corto entre encinas. Tres bunkers protegen el green: mejor quedarse corto que pasarse."
        },
        new HoleData
        {
            number = 2, par = 3, name = "La Fuente",
            tee = new Vector3(0f, 0, 24f), green = new Vector3(33f, 0, -3f), cup = new Vector3(34f, 0, -2f),
            greenRadii = new Vector2(8f, 6f), greenYaw = -30f,
            tip = "Hay que cruzar el lago de la fuente. Si la bola cae al agua: +1 golpe y se repite desde donde golpeaste."
        },
    };

    // Lago y puente (punto de Steiner: atajo sobre el agua)
    public static readonly Vector3 LakeCenter = new Vector3(16f, 0, 12f);
    public static readonly Vector2 LakeRadii = new Vector2(6f, 9f);
    public const float LakeYaw = 37f;
    public static readonly Vector3 BridgeA = new Vector3(14.9f, 0, 20.4f);
    public static readonly Vector3 BridgeB = new Vector3(24.4f, 0, 13.1f);

    // Putting green
    public static readonly Vector3 PuttingCenter = new Vector3(26f, 0, -24f);
    public static readonly Vector2 PuttingRadii = new Vector2(8f, 5.5f);
    public static readonly Vector3[] PracticeCups = { new Vector3(22f, 0, -23f), new Vector3(29f, 0, -26f), new Vector3(30f, 0, -21.5f) };

    public static List<Zone> Zones()
    {
        var z = new List<Zone>();
        HoleData h1 = Holes[0], h2 = Holes[1];

        // Hoyo 1
        z.Add(Zone.Ellipse("Salida H1", SurfaceType.Fairway, h1.tee.x, h1.tee.z, 2.6f, 2.2f));
        z.Add(Zone.Capsule("Calle H1", SurfaceType.Fairway, -34f, -9f, -31f, 12f, 6.5f));
        z.Add(Zone.Ellipse("Antegreen H1", SurfaceType.Fringe, h1.green.x, h1.green.z, h1.greenRadii.x + 1.6f, h1.greenRadii.y + 1.6f, h1.greenYaw));
        z.Add(Zone.Ellipse("Green H1", SurfaceType.Green, h1.green.x, h1.green.z, h1.greenRadii.x, h1.greenRadii.y, h1.greenYaw));
        z.Add(Zone.Ellipse("Bunker H1 este", SurfaceType.Bunker, -21.8f, 24.5f, 2.2f, 1.6f, 30f));
        z.Add(Zone.Ellipse("Bunker H1 oeste", SurfaceType.Bunker, -38.5f, 23f, 2.2f, 1.6f, -15f));
        z.Add(Zone.Ellipse("Bunker H1 frontal", SurfaceType.Bunker, -26.5f, 11.5f, 2.6f, 1.4f, -20f));

        // Hoyo 2
        z.Add(Zone.Ellipse("Salida H2", SurfaceType.Fairway, h2.tee.x, h2.tee.z, 2.6f, 2.2f));
        z.Add(Zone.Capsule("Calle H2 salida", SurfaceType.Fairway, 0.5f, 23.5f, 5f, 20.5f, 3.5f));
        z.Add(Zone.Capsule("Calle H2", SurfaceType.Fairway, 22f, 6f, 30f, 0f, 5.5f));
        z.Add(Zone.Ellipse("Antegreen H2", SurfaceType.Fringe, h2.green.x, h2.green.z, h2.greenRadii.x + 1.6f, h2.greenRadii.y + 1.6f, h2.greenYaw));
        z.Add(Zone.Ellipse("Green H2", SurfaceType.Green, h2.green.x, h2.green.z, h2.greenRadii.x, h2.greenRadii.y, h2.greenYaw));
        z.Add(Zone.Ellipse("Bunker H2 fondo", SurfaceType.Bunker, 41.3f, 1.5f, 1.8f, 2.4f, 0f));
        z.Add(Zone.Ellipse("Bunker H2 corto", SurfaceType.Bunker, 29.5f, -10.5f, 2.4f, 1.6f, -30f));
        z.Add(Zone.Ellipse("Lago de la fuente", SurfaceType.Water, LakeCenter.x, LakeCenter.z, LakeRadii.x, LakeRadii.y, LakeYaw));

        // Putting green
        z.Add(Zone.Ellipse("Antegreen prácticas", SurfaceType.Fringe, PuttingCenter.x, PuttingCenter.z, PuttingRadii.x + 1.2f, PuttingRadii.y + 1.2f));
        z.Add(Zone.Ellipse("Putting green", SurfaceType.Green, PuttingCenter.x, PuttingCenter.z, PuttingRadii.x, PuttingRadii.y));

        // Caminos (recorrido principal)
        foreach (var c in Paths) z.Add(Zone.Capsule(c.name, SurfaceType.Path, c.x0, c.z0, c.x1, c.z1, c.r));
        return z;
    }

    public struct PathSeg { public string name; public float x0, z0, x1, z1, r; }
    static PathSeg P(string n, float x0, float z0, float x1, float z1, float r = 1.1f) => new PathSeg { name = n, x0 = x0, z0 = z0, x1 = x1, z1 = z1, r = r };

    public static readonly PathSeg[] Paths =
    {
        P("Camino entrada", 0f, -41f, 0f, -33f, 2.2f),
        P("Plaza", -5f, -33f, 5f, -33f, 2.2f),
        P("Terraza a H1", -3f, -13f, -26f, -16f),
        P("H1 lateral", -26f, -16f, -23f, 6f),
        P("H1 a La Cabaña", -23f, 6f, -20f, 20f),
        P("Entrada Cabaña oeste", -20f, 20f, -16.5f, 20f),
        P("Cabaña a H2", -7.5f, 20f, -2f, 22.5f),
        P("H2 sur del lago", 2f, 19f, 5f, 4f),
        P("H2 hacia green", 5f, 4f, 22f, -8f),
        P("H2 green", 22f, -8f, 25f, -7f),
        P("Puente oeste", 3f, 22f, BridgeA.x, BridgeA.z, 0.9f),
        P("Puente este", BridgeB.x, BridgeB.z, 27f, 4f, 0.9f),
        P("Vuelta a la terraza", 24f, -9f, 12f, -14f),
        P("Terraza este", 12f, -14f, 3f, -13f),
        P("Bar a prácticas", 11f, -21f, 17f, -23f),
    };

    // ----- Edificios (rejilla de módulos de 2 m) -----
    // Códigos de cada tramo de 2 m:  W pared · V ventana · D puerta · L puerta cerrada · O hueco (arco) · espacio = nada
    public class Building
    {
        public string name;
        public Vector3 origin;      // esquina suroeste, Y = cota del suelo terminado
        public int nx, nz;
        public float wallHeight;
        public bool wood;
        public string south, north, west, east;
        public List<(bool alongX, int line, int from, string pattern)> interior = new List<(bool, int, int, string)>();
        public List<(string name, int i0, int i1, int j0, int j1, string floor)> rooms = new List<(string, int, int, int, int, string)>();

        public float Width => nx * 2f;
        public float Depth => nz * 2f;
        public Vector3 Cell(float i, float j) => origin + new Vector3(i * 2f, 0f, j * 2f);
    }

    public static Building ClubHouse()
    {
        var b = new Building
        {
            name = "Casa club",
            origin = new Vector3(-10f, 0.45f, -30f),
            nx = 10, nz = 6, wallHeight = 3f, wood = false,
            south = "WVVWDDWVVW",
            north = "WVWWVDDVVW",
            west = "WVWWVW",
            east = "WVWVDV",
        };
        b.interior.Add((false, 3, 0, "WDW"));          // x = -4: Tienda | Recepción
        b.interior.Add((false, 7, 0, "WDW"));          // x = 4: Recepción | Secretaría
        b.interior.Add((true, 3, 0, "WWWDWOWWWW"));    // z = -24: fila delantera | fila trasera
        b.interior.Add((false, 4, 3, "WWW"));          // x = -2: Vestuarios | Bar
        b.rooms.Add(("Tienda", 0, 2, 0, 2, "tile"));
        b.rooms.Add(("Recepción", 3, 6, 0, 2, "tile"));
        b.rooms.Add(("Secretaría", 7, 9, 0, 2, "tile"));
        b.rooms.Add(("Vestuarios", 0, 3, 3, 5, "tile"));
        b.rooms.Add(("Bar «Hoyo 19»", 4, 9, 3, 5, "wood"));
        return b;
    }

    public static Building Cabin()
    {
        var b = new Building
        {
            name = "La Cabaña",
            origin = new Vector3(-16f, 0.5f, 17f),
            nx = 4, nz = 3, wallHeight = 2.8f, wood = true,
            south = "WVVW",
            north = "WVVW",
            west = "WDW",
            east = "WDW",
        };
        b.rooms.Add(("Bar «La Cabaña»", 0, 3, 0, 2, "wood"));
        return b;
    }

    // Terraza de la casa club (tarima) y de La Cabaña
    public static readonly Rect ClubTerrace = new Rect(-8f, -18f, 16f, 4f);
    public static readonly Rect CabinTerrace = new Rect(-16f, 14f, 8f, 3f);

    // ----- Puntos de viaje rápido (teclas 1-7) -----
    public static readonly (string name, Vector3 pos, float yaw)[] Travel =
    {
        ("Entrada", new Vector3(0f, 0f, -34.5f), 0f),
        ("Recepción", new Vector3(0f, 0.45f, -28.3f), 0f),
        ("Terraza", new Vector3(0f, 0.45f, -15.5f), 0f),
        ("Salida Hoyo 1", new Vector3(-34.3f, 0f, -16.6f), 6.7f),
        ("La Cabaña", new Vector3(-12f, 0.5f, 15.2f), 0f),
        ("Salida Hoyo 2", new Vector3(-2f, 0f, 25.6f), 127f),
        ("Putting green", new Vector3(16.5f, 0f, -24f), 90f),
    };

    // ----- Utilidades -----
    public static Vector3 Dir(Vector3 from, Vector3 to) => Vector3.ProjectOnPlane(to - from, Vector3.up).normalized;
    public static float YawTo(Vector3 from, Vector3 to) { Vector3 d = Dir(from, to); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
}
