/// <summary>
/// Capas de física usadas por el proyecto. Se nombran en Project Settings > Tags and Layers
/// (el script de editor GolfCourseBuilder las crea automáticamente).
/// </summary>
public static class Layers
{
    /// <summary>Muros invisibles que solo frenan al jugador (p. ej. la orilla de los lagos).</summary>
    public const int PlayerBlocker = 8;

    /// <summary>Bolas de golf.</summary>
    public const int Ball = 9;

    /// <summary>Tejados (el minimapa no los dibuja para que se vea el interior de los edificios).</summary>
    public const int Roof = 10;

    /// <summary>Etiquetas que solo ve la cámara del minimapa.</summary>
    public const int MapOnly = 11;

    /// <summary>El propio jugador (no choca con las bolas).</summary>
    public const int Player = 12;

    public const int PlayerBlockerMask = 1 << PlayerBlocker;
    public const int BallMask = 1 << Ball;
}
