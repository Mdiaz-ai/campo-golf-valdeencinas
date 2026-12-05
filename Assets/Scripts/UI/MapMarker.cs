using UnityEngine;

/// <summary>Se dibuja como un punto de color en el minimapa (banderas, edificios, salidas...).</summary>
public class MapMarker : MonoBehaviour
{
    public Color color = Color.white;
    public float size = 10f;

    void Start()
    {
        if (HUD.Instance != null) HUD.Instance.AddMapMarker(transform, color, size);
    }
}
