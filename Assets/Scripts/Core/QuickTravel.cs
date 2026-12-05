using UnityEngine;

/// <summary>
/// Locomoción complementaria: desplazamiento por puntos de interés con las teclas 1-7.
/// Ahorra paseos al repetir un hoyo y sirve de "mapa mental" del recorrido.
/// </summary>
public class QuickTravel : MonoBehaviour
{
    [System.Serializable]
    public struct TravelPoint
    {
        public string name;
        public Transform point;
    }

    public TravelPoint[] points;

    void Update()
    {
        if (!FirstPersonController.IsCursorLocked) return;
        if (HUD.Instance != null && (HUD.Instance.InfoVisible || HUD.Instance.LastChoiceFrame == Time.frameCount)) return;
        for (int i = 0; i < points.Length && i < GameInput.Travel.Length; i++)
        {
            if (!GameInput.Travel[i].WasPressedThisFrame() || points[i].point == null) continue;
            Go(i);
            break;
        }
    }

    public void Go(int i)
    {
        FirstPersonController fpc = FirstPersonController.Instance;
        if (fpc == null) return;
        Transform p = points[i].point;
        fpc.TeleportTo(p.position, p.eulerAngles.y, 0f);
        HUD.Instance?.Toast($"Viaje rápido: {points[i].name}", 1.8f);
        GameAudio.PlayUI(GameAudio.Sfx.Pickup, 0.4f);
    }

    public string Describe()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < points.Length; i++)
            sb.Append($"{i + 1}: {points[i].name}" + (i < points.Length - 1 ? "   " : ""));
        return sb.ToString();
    }
}
