using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Menú FICCT → 14: vuelve a hornear el NavMesh (hay que hacerlo cada vez que cambia la geometría del edificio)
// y lo GUARDA como archivo (Assets/Scenes/Escenario/NavMesh-NavMesh.asset). Si no se guarda como archivo,
// al cerrar Unity o hacer el build el NavMesh se pierde.
public static class HornearNavMesh
{
    const string Ruta = "Assets/Scenes/Escenario/NavMesh-NavMesh.asset";

    [MenuItem("FICCT/14 - Hornear NavMesh")]
    static void Hornear()
    {
        NavMeshSurface[] superficies = Object.FindObjectsByType<NavMeshSurface>(FindObjectsSortMode.None);
        if (superficies.Length == 0)
        {
            Debug.LogError("No hay ningún NavMeshSurface en la escena.");
            return;
        }
        foreach (NavMeshSurface s in superficies)
        {
            s.BuildNavMesh();

            if (s.navMeshData != null && !EditorUtility.IsPersistent(s.navMeshData))
            {
                // Datos recién creados, solo en memoria: se guardan como archivo y la superficie los usa.
                AssetDatabase.DeleteAsset(Ruta);
                AssetDatabase.CreateAsset(s.navMeshData, Ruta);
                Debug.Log("NavMesh guardado como archivo nuevo: " + Ruta);
            }
            else if (s.navMeshData != null)
            {
                EditorUtility.SetDirty(s.navMeshData);
                Debug.Log("NavMesh actualizado en: " + AssetDatabase.GetAssetPath(s.navMeshData));
            }
            EditorUtility.SetDirty(s);
            EditorSceneManager.MarkSceneDirty(s.gameObject.scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("NavMesh horneado y guardado (" + superficies.Length + " superficie/s).");
    }
}
