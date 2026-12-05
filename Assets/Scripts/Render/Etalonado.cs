using UnityEngine;

/// <summary>
/// Postproceso de la cámara del jugador: tone mapping ACES, contraste, saturación,
/// temperatura y viñeta en una sola pasada (shader Hidden/GolfClub/Etalonado).
/// Es nuestro en vez del paquete Post Processing v2, que no compila en Unity 6.6.
/// </summary>
[RequireComponent(typeof(Camera))]
[ExecuteAlways]
public class Etalonado : MonoBehaviour
{
    [Range(0.2f, 3f)] public float exposure = 1.15f;
    [Range(0.5f, 1.5f)] public float contrast = 1.08f;
    [Range(0f, 2f)] public float saturation = 1.0f;
    [Range(0f, 1f)] public float vignette = 0.28f;
    [Tooltip("Temperatura: >1 en rojo = más cálido")] public Color tint = new Color(1.03f, 1f, 0.96f);
    public Shader shader;

    Material material;

    static readonly int ExposureId = Shader.PropertyToID("_Exposure");
    static readonly int ContrastId = Shader.PropertyToID("_Contrast");
    static readonly int SaturationId = Shader.PropertyToID("_Saturation");
    static readonly int VignetteId = Shader.PropertyToID("_Vignette");
    static readonly int TintId = Shader.PropertyToID("_Tint");

    void OnEnable()
    {
        GetComponent<Camera>().allowHDR = true;
    }

    void OnDisable()
    {
        if (material != null) DestroyImmediate(material);
        material = null;
    }

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (shader == null) shader = Shader.Find("Hidden/GolfClub/Etalonado");
        if (shader == null || !shader.isSupported) { Graphics.Blit(src, dst); return; }
        if (material == null) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };

        material.SetFloat(ExposureId, exposure);
        material.SetFloat(ContrastId, contrast);
        material.SetFloat(SaturationId, saturation);
        material.SetFloat(VignetteId, vignette);
        material.SetVector(TintId, new Vector4(tint.r, tint.g, tint.b, 1f));
        Graphics.Blit(src, dst, material);
    }
}
