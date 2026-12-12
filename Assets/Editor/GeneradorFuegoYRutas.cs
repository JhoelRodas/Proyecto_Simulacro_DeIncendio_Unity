using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Menú FICCT → 11: coloca la propagación del fuego y el humo (4b) y la ruta bloqueada (4c).
public static class GeneradorFuegoYRutas
{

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

        // 3) Ruta bloqueada: un derrumbe cierra la escalera central a unos segundos de la alarma.
        //    La barrera cruza el descanso entre la planta baja y el piso 2, así que desde los pisos de arriba
        //    la única salida que queda es la escalera de emergencia (este).
        Physics.SyncTransforms();
        Vector3 centroBarrera = new Vector3(16f, 1.6f, 13.7f);   // sobre el descanso de la escalera central
        float suelo = centroBarrera.y;
        if (Physics.Raycast(new Vector3(centroBarrera.x, 3f, centroBarrera.z), Vector3.down, out RaycastHit h, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            suelo = h.point.y;
        }

        GameObject raiz = new GameObject("RutaBloqueada");
        GameObject barrera = new GameObject("Barrera");
        barrera.transform.SetParent(raiz.transform);
        barrera.transform.position = new Vector3(centroBarrera.x, suelo, centroBarrera.z);

        // Obstáculo físico + recorte del NavMesh (Carve): cubre todo el ancho del descanso.
        Vector3 tam = new Vector3(7.8f, 2.4f, 1.4f);
        BoxCollider caja = barrera.AddComponent<BoxCollider>();
        caja.size = tam;
        caja.center = new Vector3(0f, tam.y / 2f, 0f);
        NavMeshObstacle obstaculo = barrera.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = tam;
        obstaculo.center = new Vector3(0f, tam.y / 2f, 0f);
        obstaculo.carving = true;   // ← recorta el NavMesh: las rutas se recalculan

        // Escombros: cubos amarillos y rojos apilados a lo ancho del descanso.
        Material amarillo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT/FICCT_Amarillo.mat");
        Material rojo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/FICCT/FICCT_AutoRojo.mat");
        int k = 0;
        for (int fila = 0; fila < 3; fila++)
        {
            int cuantos = 9 - fila * 2;
            for (int i = 0; i < cuantos; i++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = "Escombro_" + (++k);
                c.transform.SetParent(barrera.transform, false);
                float x = (i - (cuantos - 1) / 2f) * 0.85f;
                c.transform.localPosition = new Vector3(x, 0.4f + fila * 0.8f, Random.Range(-0.15f, 0.15f));
                c.transform.localRotation = Quaternion.Euler(0f, Random.Range(-14f, 14f), 0f);
                c.transform.localScale = new Vector3(0.8f, 0.8f, 0.9f);
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.GetComponent<Renderer>().sharedMaterial = (i + fila) % 2 == 0 ? amarillo : rojo;
            }
        }
        GameObject luz = new GameObject("Luz_roja");
        luz.transform.SetParent(barrera.transform, false);
        luz.transform.localPosition = new Vector3(0f, 2.2f, -1.2f);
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
        Debug.Log("Listo: SistemaFuego, HumoJugador y RutaBloqueada (derrumbe en la escalera central).");
    }

    static void Borrar(string nombre)
    {
        GameObject viejo = GameObject.Find(nombre);
        if (viejo != null) { Object.DestroyImmediate(viejo); }
    }
}

// Menú FICCT → 15: el jugador puede colocar bloques (clic derecho) para cerrar rutas y ver cómo las personas cambian de salida.
public static class GeneradorBloques
{
    [MenuItem("FICCT/15 - Bloques del jugador (colocar bloqueos)")]
    static void Crear()
    {
        GameObject jugador = GameObject.Find("Jugador");
        if (jugador == null) { Debug.LogError("No encuentro el objeto Jugador."); return; }

        Material bloque = Material("FICCT_BloqueJugador", new Color(0.55f, 0.36f, 0.2f), false);
        Material vista = Material("FICCT_VistaBloque", new Color(0.2f, 1f, 0.3f, 0.45f), true);

        ConstructorBloques cb = jugador.GetComponent<ConstructorBloques>();
        if (cb == null) { cb = Undo.AddComponent<ConstructorBloques>(jugador); }
        SerializedObject so = new SerializedObject(cb);
        so.FindProperty("materialBloque").objectReferenceValue = bloque;
        so.FindProperty("materialVista").objectReferenceValue = vista;
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(jugador.scene);
        Debug.Log("Listo: el jugador puede colocar bloques (clic derecho) y quitarlos (X).");
    }

    static Material Material(string nombre, Color color, bool transparente)
    {
        string ruta = "Assets/Materiales/FICCT/" + nombre + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.SetColor("_BaseColor", color);
        if (transparente)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", 5f);
            m.SetFloat("_DstBlend", 10f);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }
        EditorUtility.SetDirty(m);
        return m;
    }
}
