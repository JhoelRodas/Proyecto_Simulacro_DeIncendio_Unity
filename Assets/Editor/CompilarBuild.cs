using UnityEditor;
using UnityEngine;

// Menú FICCT → 21: genera el ejecutable de Windows en la carpeta Builds/Simulacro_FICCT.
public static class CompilarBuild
{
    [MenuItem("FICCT/21 - Compilar build de Windows")]
    static void Compilar()
    {
        string carpeta = "Builds/Simulacro_FICCT";
        BuildPlayerOptions op = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Escenario.unity" },
            locationPathName = carpeta + "/Simulacro_FICCT.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var informe = BuildPipeline.BuildPlayer(op);
        Debug.Log("BUILD resultado: " + informe.summary.result + " | tamaño " + (informe.summary.totalSize / 1048576) + " MB | errores " + informe.summary.totalErrors);
    }
}
