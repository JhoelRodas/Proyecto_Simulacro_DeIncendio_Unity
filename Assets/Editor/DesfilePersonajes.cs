using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Pone todos los personajes en fila, quietos y numerados, para revisar de un vistazo cuáles cargan bien su textura.
public static class DesfilePersonajes
{
    [MenuItem("FICCT/8 - Desfile de personajes (prueba)")]
    static void Crear()
    {
        GameObject viejo = GameObject.Find("Desfile");
        if (viejo != null)
        {
            Object.DestroyImmediate(viejo);
        }

        string[] rutas = AssetDatabase.FindAssets("Persona_ t:Prefab", new[] { "Assets/Prefabs" })
            .Select(g => AssetDatabase.GUIDToAssetPath(g))
            .Where(p => System.IO.Path.GetFileName(p).StartsWith("Persona_"))
            .OrderBy(p => p)
            .ToArray();

        GameObject raiz = new GameObject("Desfile");
        raiz.transform.position = Vector3.zero;

        // El jugador empieza en (4, 0.1, 8) mirando hacia +X; su izquierda es +Z.
        // El número 1 queda a la izquierda y el último a la derecha.
        for (int i = 0; i < rutas.Length; i++)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutas[i]);
            GameObject p = (GameObject)PrefabUtility.InstantiatePrefab(prefab, raiz.transform);
            p.name = (i + 1) + "_" + prefab.name;

            // Se quitan los componentes de juego: aquí solo se quiere ver el modelo.
            foreach (PersonaSimulacro s in p.GetComponentsInChildren<PersonaSimulacro>()) { Object.DestroyImmediate(s); }
            foreach (NavMeshAgent a in p.GetComponentsInChildren<NavMeshAgent>()) { Object.DestroyImmediate(a); }

            float z = 8f + (rutas.Length - 1) * 0.6f - i * 1.2f;
            p.transform.position = new Vector3(9f, 0.1f, z);
            p.transform.rotation = Quaternion.Euler(0f, -90f, 0f);   // mirando hacia el jugador

            GameObject cartel = new GameObject("Cartel");
            cartel.transform.SetParent(p.transform);
            cartel.transform.position = p.transform.position + Vector3.up * 2.3f;
            cartel.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            TextMesh tm = cartel.AddComponent<TextMesh>();
            tm.text = (i + 1) + "\n" + prefab.name.Replace("Persona_", "");
            tm.fontSize = 48;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.LowerCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.yellow;
        }

        Debug.Log("Desfile: " + rutas.Length + " personajes. De izquierda a derecha: " +
                  string.Join(", ", rutas.Select(r => System.IO.Path.GetFileNameWithoutExtension(r))));
    }
}
