using System.Linq;
using UnityEditor;
using UnityEngine;

// Prepara las animaciones gratuitas de Quaternius (licencia CC0): las deja como Humanoid,
// activa el bucle en las que terminan en "_Loop" y lista los nombres de todas.
// Menú: FICCT → 16 - Importar animaciones Quaternius.
public static class ImportarQuaternius
{
    static readonly string[] Rutas = { "Assets/Personajes/Quaternius/Quaternius_Animaciones.fbx", "Assets/Personajes/Quaternius/Quaternius_Animaciones2.fbx" };

    //[MenuItem("FICCT/16 - Importar animaciones Quaternius")]
    static void Importar()
    {
        foreach (string r in Rutas) { Importar(r); }
    }

    static void Importar(string Ruta)
    {
        AssetDatabase.ImportAsset(Ruta, ImportAssetOptions.ForceUpdate);
        ModelImporter imp = AssetImporter.GetAtPath(Ruta) as ModelImporter;
        if (imp == null) { Debug.LogError("No encuentro " + Ruta); return; }

        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = true;
        ModelImporterClipAnimation[] clips = imp.defaultClipAnimations;
        foreach (ModelImporterClipAnimation c in clips)
        {
            c.loopTime = c.name.EndsWith("_Loop");
            c.lockRootRotation = true;
            c.lockRootHeightY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            c.keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = clips;
        imp.SaveAndReimport();

        string[] nombres = AssetDatabase.LoadAllAssetsAtPath(Ruta).OfType<AnimationClip>()
            .Where(a => !a.name.StartsWith("__preview")).Select(a => a.name).OrderBy(n => n).ToArray();
        Debug.Log("QUATERNIUS clips (" + nombres.Length + "): " + string.Join(", ", nombres));
    }
}
