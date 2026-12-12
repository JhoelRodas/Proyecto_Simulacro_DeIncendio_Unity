using System.Linq;
using UnityEditor;
using UnityEngine;

// Configura solo los archivos de Assets/Personajes al importarlos:
//  - todos son Humanoid (así cualquier animación sirve para cualquier personaje)
//  - las animaciones se repiten en bucle
//  - los materiales pasan al shader de URP (los FBX traen shaders que se ven rosados en URP)
public class ImportadorPersonajes : AssetPostprocessor
{
    const string Carpeta = "Assets/Personajes";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Carpeta))
        {
            return;
        }

        ModelImporter importador = (ModelImporter)assetImporter;
        importador.animationType = ModelImporterAnimationType.Human;

        bool esAnimacion = assetPath.Contains("/Animaciones/") || assetPath.Contains("/Quaternius/");
        importador.importAnimation = esAnimacion;
        // El bucle de las animaciones NO se pone aquí (los clips aún no se conocen y se borraría):
        // lo hace ActivarBucles() después de importar.
    }

    // Activa "Loop Time" en todas las animaciones de Assets/Personajes/Animaciones.
    // Debe hacerse DESPUÉS de importar (aquí ya se conocen los clips del FBX).
    public static void ActivarBucles()
    {

        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Carpeta + "/Animaciones" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            ModelImporter imp = AssetImporter.GetAtPath(ruta) as ModelImporter;
            if (imp == null)
            {
                continue;
            }
            // Primero se restaura el avatar propio y se reimporta: sin eso el FBX puede quedar sin clips.
            if (imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                imp.sourceAvatar = null;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
                imp = AssetImporter.GetAtPath(ruta) as ModelImporter;
                Debug.Log("Avatar restaurado: " + ruta);
            }

            ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
            if (clips.Length == 0)
            {
                Debug.LogWarning("Sin clips en " + ruta);
                continue;
            }
            foreach (ModelImporterClipAnimation c in clips)
            {
                c.loopTime = true;
                c.loopPose = true;            }
            imp.clipAnimations = clips;
            // Cada animación vuelve a usar su propio avatar (copiar el de Ch03 las rompió: ver documentación).
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.SaveAndReimport();
            Debug.Log("Bucle activado: " + ruta);
        }
    }

    // Se llama por cada material que trae un FBX.
    void OnPostprocessMaterial(Material material)
    {
        if (!assetPath.StartsWith(Carpeta))
        {
            return;
        }

        Texture textura = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
        Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;

        Shader urp = Shader.Find("Universal Render Pipeline/Lit");
        if (urp == null)
        {
            return;
        }
        material.shader = urp;
        material.SetColor("_BaseColor", color);
        if (textura != null)
        {
            material.SetTexture("_BaseMap", textura);
        }
    }
}
