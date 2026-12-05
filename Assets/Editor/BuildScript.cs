using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Genera la build WebGL (la que se publica en GitHub Pages) desde el menú o en modo batch:
/// Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod BuildScript.BuildWebGL
/// </summary>
public static class BuildScript
{
    const string OutputDir = "Builds/WebGL";

    [MenuItem("Golf/Build WebGL")]
    public static void BuildWebGL()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) scenes = new[] { GolfCourseBuilder.ScenePath };

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded) MakeTemplateResponsive(OutputDir);
        Debug.Log($"[BuildScript] Resultado: {report.summary.result}, tamaño {report.summary.totalSize / (1024f * 1024f):0.0} MB, {report.summary.totalTime}");
        if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    /// <summary>
    /// La plantilla por defecto de Unity deja el lienzo a tamaño fijo y en pantallas bajas
    /// se corta por arriba. Lo ajustamos para que ocupe toda la ventana del navegador.
    /// </summary>
    static void MakeTemplateResponsive(string dir)
    {
        string htmlPath = Path.Combine(dir, "index.html");
        string cssPath = Path.Combine(dir, "TemplateData", "style.css");
        if (!File.Exists(htmlPath) || !File.Exists(cssPath)) return;

        string html = File.ReadAllText(htmlPath);
        html = Regex.Replace(html, "fullscreenContainer\\.style\\.width = \"\\d+px\";", "fullscreenContainer.style.width = \"100vw\";");
        html = Regex.Replace(html, "fullscreenContainer\\.style\\.height = \"\\d+px\";", "fullscreenContainer.style.height = \"calc(100vh - 38px)\";");
        html = Regex.Replace(html, "<title>.*?</title>", $"<title>{PlayerSettings.productName}</title>");
        File.WriteAllText(htmlPath, html);

        const string marker = "/* GolfClub: lienzo a pantalla completa */";
        string css = File.ReadAllText(cssPath);
        if (!css.Contains(marker))
        {
            css += "\n" + marker + "\n" +
                   "html, body { height: 100%; overflow: hidden; background: #16261a }\n" +
                   "#unity-container.unity-desktop { left: 0; top: 0; transform: none; width: 100%; height: 100% }\n" +
                   "#unity-build-title { color: #e8efe6 }\n";
            File.WriteAllText(cssPath, css);
        }
    }
}
