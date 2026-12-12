using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Menú FICCT → 11: coloca la propagación del fuego y el humo (4b) y la ruta bloqueada (4c).
public static class GeneradorFuegoYRutas
{
    // La barrera cierra el pasillo sur de la planta baja antes de la salida de emergencia (que está en X = 63.5).
    const float XBarrera = 59.5f;

    [MenuItem("FICCT/11 - Fuego que se propaga, humo y ruta bloqueada")]
    static void Crear()
    {
        GameObject jugador = GameObject.Find("Jugador");
        GameObject fuegoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Fuego.prefab");
        if (jugador == null || fuegoPrefab == null)
        {
            Debug.LogError("Falta el objeto Jugador o el prefab Fuego.");
            return;
        }

        Borrar("SistemaFuego");
        Borrar("RutaBloqueada");

        // 1) Propagación del fuego y del humo.
        GameObject sf = new GameObject("SistemaFuego");
        SistemaFuego sistema = sf.AddComponent<SistemaFuego>();
        SerializedObject so = new SerializedObject(sistema);
        so.FindProperty("fuegoPrefab").objectReferenceValue = fuegoPrefab.GetComponent<Fuego>();
        so.ApplyModifiedProperties();

        // 2) El humo hace daño al jugador (más de pie que agachado).
        if (jugador.GetComponent<HumoJugador>() == null)
        {
            Undo.AddComponent<HumoJugador>(jugador);
        }

        // 3) Ruta bloqueada: la barrera se activa sola unos segundos después de la alarma.
        Physics.SyncTransforms();
        float suelo = 0.05f;
        if (Physics.Raycast(new Vector3(XBarrera, 2f, 1.8f), Vector3.down, out RaycastHit h, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            suelo = h.point.y;
        }

        GameObject raiz = new GameObject("RutaBloqueada");
        GameObject barrera = new GameObject("Barrera");
        barrera.transform.SetParent(raiz.transform);
        barrera.transform.position = new Vector3(XBarrera, suelo, 1.8f);

        // Obstáculo físico + recorte del NavMesh (Carve).
        Vector3 tam = new Vector3(0.9f, 2.4f, 3.6f);
        BoxCollider caja = barrera.AddComponent<BoxCollider>();
        caja.size = tam;
        caja.center = new Vector3(0f, tam.y / 2f, 0f);
        NavMeshObstacle obstaculo = barrera.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = tam;
        obstaculo.center = new Vector3(0f, tam.y / 2f, 0f);
        obstaculo.carving = true;   // ← recorta el NavMesh: las rutas se recalculan

        // Escombros: cubos amarillos y rojos apilados.
        Material amarillo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT/FICCT_Amarillo.mat");
        Material rojo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT/FICCT_AutoRojo.mat");
        int k = 0;
        for (int fila = 0; fila < 3; fila++)
        {
            int cuantos = 4 - fila;
            for (int i = 0; i < cuantos; i++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = "Escombro_" + (++k);
                c.transform.SetParent(barrera.transform, false);
                float z = (i - (cuantos - 1) / 2f) * 0.9f;
                c.transform.localPosition = new Vector3(0f, 0.4f + fila * 0.8f, z);
                c.transform.localRotation = Quaternion.Euler(0f, Random.Range(-12f, 12f), 0f);
                c.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.GetComponent<Renderer>().sharedMaterial = (i + fila) % 2 == 0 ? amarillo : rojo;
            }
        }
        GameObject luz = new GameObject("Luz_roja");
        luz.transform.SetParent(barrera.transform, false);
        luz.transform.localPosition = new Vector3(-1f, 2.2f, 0f);
        Light l = luz.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = Color.red;
        l.range = 6f;
        l.intensity = 2f;

        barrera.SetActive(false);   // aparece cuando suena la alarma + unos segundos

        RutaBloqueada rb = raiz.AddComponent<RutaBloqueada>();
        SerializedObject so2 = new SerializedObject(rb);
        so2.FindProperty("barrera").objectReferenceValue = barrera;
        so2.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(jugador.scene);
        Debug.Log("Listo: SistemaFuego, HumoJugador y RutaBloqueada (barrera en X=" + XBarrera + ").");
    }

    static void Borrar(string nombre)
    {
        GameObject viejo = GameObject.Find(nombre);
        if (viejo != null) { Object.DestroyImmediate(viejo); }
    }
}
