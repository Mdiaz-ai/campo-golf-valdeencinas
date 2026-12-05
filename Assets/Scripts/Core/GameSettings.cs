using UnityEngine;

/// <summary>
/// Opciones del jugador (se guardan con PlayerPrefs, también en WebGL).
/// El temblor de cámara se puede quitar: el juice no debe marear a nadie (accesibilidad).
/// </summary>
public static class GameSettings
{
    public const float DefaultSensitivity = 0.12f;

    public static float Sensitivity { get; private set; } = DefaultSensitivity;
    public static bool ScreenShake { get; private set; } = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Load()
    {
        Sensitivity = PlayerPrefs.GetFloat("golf.sensitivity", DefaultSensitivity);
        ScreenShake = PlayerPrefs.GetInt("golf.shake", 1) == 1;
    }

    public static void SetSensitivity(float value)
    {
        Sensitivity = Mathf.Clamp(value, 0.02f, 0.5f);
        PlayerPrefs.SetFloat("golf.sensitivity", Sensitivity);
        PlayerPrefs.Save();
    }

    public static void SetScreenShake(bool on)
    {
        ScreenShake = on;
        PlayerPrefs.SetInt("golf.shake", on ? 1 : 0);
        PlayerPrefs.Save();
    }
}
