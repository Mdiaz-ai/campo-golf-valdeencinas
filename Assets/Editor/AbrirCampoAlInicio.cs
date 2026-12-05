using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Al abrir el proyecto, si no hay ninguna escena abierta (o es una vacía sin guardar),
/// abre directamente el campo. Así quien clone el repo no tiene que buscar la escena.
/// </summary>
[InitializeOnLoad]
static class AbrirCampoAlInicio
{
    static AbrirCampoAlInicio()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var active = EditorSceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path) || active.isDirty) return;
            if (System.IO.File.Exists(GolfCourseBuilder.ScenePath))
                EditorSceneManager.OpenScene(GolfCourseBuilder.ScenePath);
        };
    }
}
